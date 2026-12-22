using Microsoft.Data.Sqlite;

namespace MarsTown.Store;

/// <summary>The reads <see cref="ColonyStore.ReadTogether"/> runs on its one connection; valid only inside it.</summary>
public sealed class StoreReads
{
    private readonly SqliteConnection? connection;

    internal StoreReads(SqliteConnection? connection) => this.connection = connection;

    /// <summary>False when there is no database with a schema yet: every read then answers nothing.</summary>
    public bool HasDatabase => connection is not null;

    /// <summary>The event history, oldest first, as <see cref="ColonyStore.History"/> gives it.</summary>
    public QueryResult History(HistoryFilter filter) => HistoryQuery.History(connection, filter);

    /// <summary>The values of the <c>settings</c> rows named by <paramref name="keys"/> that exist; none without a database.</summary>
    public IReadOnlyDictionary<string, string> Settings(params string[] keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        if (connection is null || keys.Length == 0)
        {
            return values;
        }

        using var command = connection.CreateCommand();
        var names = keys.Select((key, i) =>
        {
            command.Parameters.AddWithValue($"$k{i}", key);
            return $"$k{i}";
        }).ToList();
        command.CommandText = $"SELECT key, value FROM settings WHERE key IN ({string.Join(", ", names)});";
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            values[reader.GetString(0)] = reader.GetString(1);
        }

        return values;
    }
}
