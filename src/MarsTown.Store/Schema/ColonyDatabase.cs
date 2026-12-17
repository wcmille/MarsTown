using Microsoft.Data.Sqlite;

namespace MarsTown.Store;

/// <summary>Opens the colony database: created with its schema for writing, read-only for queries.</summary>
internal static class ColonyDatabase
{
    public const int SchemaVersion = 2;

    private const string DerivedMarker = "\n-- @derived";

    private static readonly Lazy<string> SchemaSql = new(() =>
    {
        using var stream = typeof(ColonyDatabase).Assembly.GetManifestResourceStream("MarsTown.Store.Schema.schema.sql")
            ?? throw new InvalidOperationException("schema.sql is not embedded");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().Replace(
            "-- {detail-rules}",
            $"SELECT RAISE(ABORT, field || ': ' || message) FROM ({DetailRules.Violations("NEW.report")} ORDER BY ord, sub LIMIT 1);",
            StringComparison.Ordinal);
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
                var version = UserVersion(connection);
                if (version == 0)
                {
                    Execute(connection, SchemaSql.Value, transaction);
                }
                else if (version < SchemaVersion)
                {
                    Migrate(connection, transaction);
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

        var version = 0L;
        var connection = Prepared(Open(path, SqliteOpenMode.ReadOnly, busyTimeout), c =>
        {
            version = UserVersion(c);
            return version >= SchemaVersion;
        });
        if (connection is not null || version == 0)
        {
            return connection;
        }

        // A store written by an older tool: migrate it once, then read.
        OpenForWrite(path, busyTimeout).Dispose();
        return Prepared(Open(path, SqliteOpenMode.ReadOnly, busyTimeout), c => UserVersion(c) >= SchemaVersion);
    }

    /// <summary>The schema version of the file, read-only and without migrating; null when there is no file.</summary>
    public static long? VersionOnDisk(string path, TimeSpan busyTimeout)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        using var connection = Open(path, SqliteOpenMode.ReadOnly, busyTimeout);
        return UserVersion(connection);
    }

    /// <summary>
    /// Schema 1 to 2: the events table is rebuilt (SQLite cannot change its kind check in place) with every row
    /// copied unchanged, and the derived objects are created again. Runs inside the caller's IMMEDIATE transaction.
    /// </summary>
    private static void Migrate(SqliteConnection connection, SqliteTransaction transaction)
    {
        var marker = SchemaSql.Value.IndexOf(DerivedMarker, StringComparison.Ordinal);
        var tables = SchemaSql.Value[..marker];
        var derived = SchemaSql.Value[marker..];

        var drops = new List<string>();
        using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = """
                SELECT type, name FROM sqlite_master
                 WHERE type = 'view' OR (type IN ('trigger', 'index') AND tbl_name = 'events' AND sql IS NOT NULL);
                """;
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                drops.Add($"DROP {reader.GetString(0).ToUpperInvariant()} IF EXISTS \"{reader.GetString(1)}\";");
            }
        }

        foreach (var drop in drops)
        {
            Execute(connection, drop, transaction);
        }

        Execute(connection, "ALTER TABLE events RENAME TO events_v1;", transaction);
        Execute(connection, tables, transaction);
        Execute(connection, "INSERT INTO events SELECT * FROM events_v1; DROP TABLE events_v1;", transaction);
        Execute(connection, derived, transaction);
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
