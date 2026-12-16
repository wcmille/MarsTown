using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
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
        using var document = JsonDocument.Parse(reportJson);
        var root = document.RootElement;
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
        command.Parameters.AddWithValue("$template_version", root.GetProperty("template_version").GetInt64());
        command.Parameters.AddWithValue("$actor", root.GetProperty("actor").GetString());
        command.Parameters.AddWithValue("$agent", root.GetProperty("agent").GetString());
        command.Parameters.AddWithValue("$kind", root.GetProperty("kind").GetString());
        command.Parameters.AddWithValue("$feature", OptionalText(root, "feature"));
        command.Parameters.AddWithValue("$place_type", OptionalText(root, "place_type"));
        command.Parameters.AddWithValue("$message", OptionalText(root, "message"));
        command.Parameters.AddWithValue("$detail", root.TryGetProperty("detail", out var detail) ? detail.GetRawText() : DBNull.Value);
        command.Parameters.AddWithValue("$report", reportJson);
        var id = (long)command.ExecuteScalar()!;
        return new ReportStored(id, recordedAt);
    }

    /// <summary>The event history, oldest first.</summary>
    public QueryResult History(HistoryFilter filter)
    {
        var rows = new List<JsonObject>();
        using var connection = ColonyDatabase.OpenForRead(Repository.DatabasePath, BusyTimeout);
        if (connection is not null)
        {
            using var command = connection.CreateCommand();
            command.CommandText = $"SELECT {EventRows.Columns} FROM events ORDER BY id;";
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                rows.Add(EventRows.Read(reader));
            }
        }

        return new QueryResult("history", null, rows, []);
    }

    private static object OptionalText(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) ? value.GetString()! : DBNull.Value;
}
