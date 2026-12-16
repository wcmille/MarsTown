using System.Globalization;
using Microsoft.Data.Sqlite;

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

    /// <summary>Where each agent is now: one row per agent with its latest event (FR-008).</summary>
    public QueryResult AgentsNow() => Read(HistoryQuery.AgentsNow);

    /// <summary>Is anyone on this feature? Null lists everyone on any feature (FR-011).</summary>
    public QueryResult OnFeature(string? feature) => Read(c => OnThisQuery.OnFeature(c, Clock, feature));

    /// <summary>Is anyone in this worktree? Null lists everyone in any worktree (FR-011).</summary>
    public QueryResult InWorktree(string? worktreePath) => Read(c => OnThisQuery.InWorktree(c, Clock, worktreePath));

    /// <summary>The latest recorded status of each spec; with <paramref name="status"/>, only specs in that status (FR-020).</summary>
    public QueryResult SpecStatus(string? status) => Read(c => SpecStatusQuery.Run(c, status));

    /// <summary>The event history, oldest first (FR-010).</summary>
    public QueryResult History(HistoryFilter filter) => Read(c => HistoryQuery.History(c, filter));

    /// <summary>Runs a query on a read-only connection, or on none when there is no database yet (plan A9).</summary>
    private QueryResult Read(Func<SqliteConnection?, QueryResult> query)
    {
        using var connection = ColonyDatabase.OpenForRead(Repository.DatabasePath, BusyTimeout);
        return query(connection);
    }

    private static object Nullable(string? value) => value is null ? DBNull.Value : value;
}
