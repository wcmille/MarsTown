using Microsoft.Data.Sqlite;

namespace MarsTown.Store;

/// <summary>The reads <see cref="ColonyStore.ReadTogether"/> runs on its one connection; valid only inside it.</summary>
public sealed class StoreReads
{
    private readonly SqliteConnection? connection;
    private readonly IClock clock;
    private readonly Func<QueryResult, QueryResult> counted;

    /// <summary>Reads on <paramref name="connection"/>; <paramref name="counted"/> adds each result's rows to the store's count.</summary>
    internal StoreReads(SqliteConnection? connection, IClock clock, Func<QueryResult, QueryResult> counted)
    {
        this.connection = connection;
        this.clock = clock;
        this.counted = counted;
    }

    /// <summary>False when there is no database with a schema yet: every read then answers nothing.</summary>
    public bool HasDatabase => connection is not null;

    /// <summary>The event history, oldest first, as <see cref="ColonyStore.History"/> gives it.</summary>
    public QueryResult History(HistoryFilter filter) => counted(HistoryQuery.History(connection, filter));

    /// <summary>As <see cref="ColonyStore.AgentsNow"/>.</summary>
    public QueryResult AgentsNow() => counted(HistoryQuery.AgentsNow(connection));

    /// <summary>As <see cref="ColonyStore.OnFeature"/>.</summary>
    public QueryResult OnFeature(string? feature) => counted(OnThisQuery.OnFeature(connection, clock, feature));

    /// <summary>As <see cref="ColonyStore.InWorktree"/>.</summary>
    public QueryResult InWorktree(string? worktreePath) => counted(OnThisQuery.InWorktree(connection, clock, worktreePath));

    /// <summary>As <see cref="ColonyStore.SpecStatus"/>.</summary>
    public QueryResult SpecStatus(string? status) => counted(SpecStatusQuery.Run(connection, status));

    /// <summary>As <see cref="ColonyStore.SubjectState"/>.</summary>
    public QueryResult SubjectState() => counted(DeskQuery.SubjectState(connection));

    /// <summary>
    /// The newest event's id and time; null when there is none. Events are never updated or deleted, so while this is
    /// the same, every read of the events that does not depend on the clock answers the same (perf D1).
    /// </summary>
    public NewestEvent? NewestEvent()
    {
        if (connection is null)
        {
            return null;
        }

        using var command = connection.CreateCommand();
        command.CommandText = "SELECT id, recorded_at FROM events ORDER BY id DESC LIMIT 1;";
        using var reader = command.ExecuteReader();
        return reader.Read() ? new NewestEvent(reader.GetInt64(0), reader.GetString(1)) : null;
    }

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

/// <summary>The newest event of a store: its id and recorded time, the marker of what the store holds.</summary>
public sealed record NewestEvent(long Id, string RecordedAt);
