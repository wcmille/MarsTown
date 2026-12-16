using Microsoft.Data.Sqlite;

namespace MarsTown.Aliens.Tests.Harness;

/// <summary>Test-only SQLite helpers.</summary>
public static class SqliteFiles
{
    /// <summary>Folds the write-ahead log into the database file, so its bytes show every write.</summary>
    public static void Checkpoint(string path)
    {
        using (var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString()))
        {
            db.Open();
            using var command = db.CreateCommand();
            command.CommandText = "PRAGMA wal_checkpoint(TRUNCATE);";
            command.ExecuteNonQuery();
        }

        SqliteConnection.ClearAllPools();
    }
}
