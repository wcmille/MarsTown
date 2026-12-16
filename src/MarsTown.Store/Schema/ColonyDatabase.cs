using Microsoft.Data.Sqlite;

namespace MarsTown.Store;

/// <summary>Opens the colony database: created with its schema for writing, read-only for queries.</summary>
internal static class ColonyDatabase
{
    public const int SchemaVersion = 1;

    private static readonly Lazy<string> SchemaSql = new(() =>
    {
        using var stream = typeof(ColonyDatabase).Assembly.GetManifestResourceStream("MarsTown.Store.Schema.schema.sql")
            ?? throw new InvalidOperationException("schema.sql is not embedded");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    });

    /// <summary>Opens for writing, creating the file, WAL mode and the schema when needed.</summary>
    public static SqliteConnection OpenForWrite(string path, TimeSpan busyTimeout)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var connection = Open(path, SqliteOpenMode.ReadWriteCreate, busyTimeout);
        Execute(connection, "PRAGMA journal_mode = WAL;");
        if (UserVersion(connection) < SchemaVersion)
        {
            using var transaction = connection.BeginTransaction(deferred: false);
            if (UserVersion(connection) < SchemaVersion)
            {
                Execute(connection, SchemaSql.Value, transaction);
            }

            transaction.Commit();
        }

        return connection;
    }

    /// <summary>
    /// Opens read-only; null when there is no database yet (plan A9: queries never create it), including a file
    /// whose first writer has not committed the schema yet.
    /// </summary>
    public static SqliteConnection? OpenForRead(string path, TimeSpan busyTimeout)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        var connection = Open(path, SqliteOpenMode.ReadOnly, busyTimeout);
        if (UserVersion(connection) >= SchemaVersion)
        {
            return connection;
        }

        connection.Dispose();
        return null;
    }

    private static SqliteConnection Open(string path, SqliteOpenMode mode, TimeSpan busyTimeout)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = mode,
            Pooling = false,
            DefaultTimeout = Math.Max(1, (int)Math.Ceiling(busyTimeout.TotalSeconds)),
        }.ToString());
        connection.Open();
        Execute(connection, $"PRAGMA busy_timeout = {(int)busyTimeout.TotalMilliseconds};");
        return connection;
    }

    private static long UserVersion(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA user_version;";
        return (long)command.ExecuteScalar()!;
    }

    private static void Execute(SqliteConnection connection, string sql, SqliteTransaction? transaction = null)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
