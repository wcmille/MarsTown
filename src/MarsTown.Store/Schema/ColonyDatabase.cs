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
        return Prepared(Open(path, SqliteOpenMode.ReadWriteCreate, busyTimeout), connection =>
        {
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

            return true;
        })!;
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

        return Prepared(Open(path, SqliteOpenMode.ReadOnly, busyTimeout), connection => UserVersion(connection) >= SchemaVersion);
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
        return Prepared(connection, c =>
        {
            Execute(c, $"PRAGMA busy_timeout = {(int)busyTimeout.TotalMilliseconds};");
            return true;
        })!;
    }

    /// <summary>
    /// Runs <paramref name="setup"/>; returns the connection when it answers true, otherwise (or when it throws)
    /// disposes it, so a failed open never keeps the file open.
    /// </summary>
    private static SqliteConnection? Prepared(SqliteConnection connection, Func<SqliteConnection, bool> setup)
    {
        try
        {
            if (setup(connection))
            {
                return connection;
            }
        }
        catch
        {
            connection.Dispose();
            throw;
        }

        connection.Dispose();
        return null;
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
