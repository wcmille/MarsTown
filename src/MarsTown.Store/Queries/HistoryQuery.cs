using Microsoft.Data.Sqlite;

namespace MarsTown.Store;

/// <summary>The raw event history and the latest event per agent (FR-008, FR-010).</summary>
internal static class HistoryQuery
{
    /// <summary>Events matching every given filter, oldest first. All values are bound as parameters (FR-014).</summary>
    public static QueryResult History(SqliteConnection? connection, HistoryFilter filter)
    {
        if (connection is null)
        {
            return new QueryResult("history", null, [], []);
        }

        using var command = connection.CreateCommand();
        var where = new List<string>();

        void Add(string condition, string parameter, object? value)
        {
            if (value is not null)
            {
                where.Add(condition);
                command.Parameters.AddWithValue(parameter, value);
            }
        }

        Add("agent = $agent COLLATE NOCASE", "$agent", filter.Agent);
        Add("actor = $actor", "$actor", filter.Actor);
        Add("worktree_path = $worktree COLLATE NOCASE", "$worktree", string.IsNullOrWhiteSpace(filter.Worktree) ? null : RepositoryLocator.NormalizePath(filter.Worktree));
        Add("branch = $branch", "$branch", filter.Branch);
        Add("feature = $feature", "$feature", filter.Feature);
        Add("place_type = $place_type", "$place_type", filter.PlaceType);
        Add("kind = $kind", "$kind", filter.Kind);
        Add("recorded_at >= $since", "$since", filter.Since is { } since ? ColonyStore.FormatTime(since) : null);
        Add("recorded_at < $until", "$until", filter.Until is { } until ? ColonyStore.FormatTime(until) : null);

        if (filter.EventIds is { } ids)
        {
            var names = ids.Distinct().Select((id, i) =>
            {
                command.Parameters.AddWithValue($"$id{i}", id);
                return $"$id{i}";
            }).ToList();
            where.Add(names.Count == 0 ? "0" : $"id IN ({string.Join(", ", names)})");
        }

        var whereClause = where.Count > 0 ? "WHERE " + string.Join(" AND ", where) : string.Empty;
        if (filter.Limit is { } limit)
        {
            // The latest rows only: the database stops after the limit, newest first, and they are turned back to oldest first.
            command.Parameters.AddWithValue("$limit", Math.Max(limit, 0));
            command.CommandText = $"SELECT * FROM (SELECT {EventRows.Columns} FROM events {whereClause} ORDER BY id DESC LIMIT $limit) ORDER BY id;";
        }
        else
        {
            command.CommandText = $"SELECT {EventRows.Columns} FROM events {whereClause} ORDER BY id;";
        }

        return EventRows.Query("history", command);
    }

    /// <summary>One row per agent: its latest event (view <c>v_latest_per_agent</c>).</summary>
    public static QueryResult AgentsNow(SqliteConnection? connection)
    {
        if (connection is null)
        {
            return new QueryResult("agents-now", null, [], []);
        }

        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {EventRows.Columns} FROM v_latest_per_agent ORDER BY agent;";
        return EventRows.Query("agents-now", command);
    }
}
