using System.Globalization;
using System.Text.Json.Nodes;

namespace MarsTown.Store;

/// <summary>The colony store of one repository: append reports, answer queries.</summary>
public sealed class ColonyStore(RepositoryInfo repository, IClock clock)
{
    public static readonly TimeSpan DefaultBusyTimeout = TimeSpan.FromSeconds(5);

    public RepositoryInfo Repository { get; } = repository;

    public IClock Clock { get; } = clock;

    /// <summary>How long a write waits for another writer before it fails (research R7).</summary>
    public TimeSpan BusyTimeout { get; init; } = DefaultBusyTimeout;

    /// <summary>The store's time format: UTC, ISO 8601, milliseconds (plan A7).</summary>
    public static string FormatTime(DateTimeOffset time) =>
        time.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);

    /// <summary>Appends a report as an event, with the caller's worktree, branch and the store's time.</summary>
    public ReportResult Report(string reportJson)
    {
        var validation = ReportValidator.Validate(reportJson);
        if (validation.Report is not { } report)
        {
            return new ReportRejected(validation.Reasons);
        }

        var recordedAt = FormatTime(Clock.UtcNow);

        using var connection = ColonyDatabase.OpenForWrite(Repository.DatabasePath, BusyTimeout);
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO events (recorded_at, worktree_path, branch, template_version, actor, agent, kind,
                                feature, place_type, message, detail, report)
            VALUES ($recorded_at, $worktree_path, $branch, $template_version, $actor, $agent, $kind,
                    $feature, $place_type, $message, $detail, $report)
            RETURNING id;
            """;
        command.Parameters.AddWithValue("$recorded_at", recordedAt);
        command.Parameters.AddWithValue("$worktree_path", Repository.WorktreePath);
        command.Parameters.AddWithValue("$branch", Repository.Branch);
        command.Parameters.AddWithValue("$template_version", report.TemplateVersion);
        command.Parameters.AddWithValue("$actor", report.Actor);
        command.Parameters.AddWithValue("$agent", report.Agent);
        command.Parameters.AddWithValue("$kind", report.Kind);
        command.Parameters.AddWithValue("$feature", Nullable(report.Feature));
        command.Parameters.AddWithValue("$place_type", Nullable(report.PlaceType));
        command.Parameters.AddWithValue("$message", Nullable(report.Message));
        command.Parameters.AddWithValue("$detail", Nullable(report.DetailJson));
        command.Parameters.AddWithValue("$report", reportJson);
        var id = (long)command.ExecuteScalar()!;
        return new ReportStored(id, recordedAt);
    }

    /// <summary>Is anyone on this feature? (FR-011)</summary>
    public QueryResult OnFeature(string feature)
    {
        using var connection = ColonyDatabase.OpenForRead(Repository.DatabasePath, BusyTimeout);
        return OnThisQuery.OnFeature(connection, Clock, feature);
    }

    /// <summary>Is anyone in this worktree? (FR-011)</summary>
    public QueryResult InWorktree(string worktreePath)
    {
        using var connection = ColonyDatabase.OpenForRead(Repository.DatabasePath, BusyTimeout);
        return OnThisQuery.InWorktree(connection, Clock, worktreePath);
    }

    /// <summary>The event history, oldest first.</summary>
    public QueryResult History(HistoryFilter filter)
    {
        var rows = new List<JsonObject>();
        using var connection = ColonyDatabase.OpenForRead(Repository.DatabasePath, BusyTimeout);
        if (connection is not null)
        {
            using var command = connection.CreateCommand();
            var where = new List<string>();
            if (filter.Worktree is { } worktree)
            {
                where.Add("worktree_path = $worktree COLLATE NOCASE");
                command.Parameters.AddWithValue("$worktree", RepositoryLocator.NormalizePath(worktree));
            }

            var whereClause = where.Count > 0 ? "WHERE " + string.Join(" AND ", where) : string.Empty;
            command.CommandText = $"SELECT {EventRows.Columns} FROM events {whereClause} ORDER BY id;";
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                rows.Add(EventRows.Read(reader));
            }
        }

        return new QueryResult("history", null, rows, []);
    }

    private static object Nullable(string? value) => value is null ? DBNull.Value : value;
}
