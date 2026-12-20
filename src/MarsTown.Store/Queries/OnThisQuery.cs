using System.Globalization;
using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;

namespace MarsTown.Store;

/// <summary>
/// "Is anyone already on this?" (FR-011): agents whose latest presence report for the feature or worktree is
/// not <c>done</c> and younger than the expiry, measured with the store's clock (plan A2, A8).
/// </summary>
internal static class OnThisQuery
{
    public const string OnIt = "on it";
    public const string Nobody = "nobody";

    /// <summary>Who is on <paramref name="feature"/>; null lists everyone on any feature.</summary>
    public static QueryResult OnFeature(SqliteConnection? connection, IClock clock, string? feature) =>
        Run(connection, clock, "on-feature", "v_latest_per_agent_feature", feature is null ? null : "feature = $key", feature);

    /// <summary>Who is in the worktree at <paramref name="worktreePath"/>; null or blank lists everyone in any worktree.</summary>
    public static QueryResult InWorktree(SqliteConnection? connection, IClock clock, string? worktreePath) =>
        string.IsNullOrWhiteSpace(worktreePath)
            ? Run(connection, clock, "in-worktree", "v_latest_per_agent_worktree", null, null)
            : Run(connection, clock, "in-worktree", "v_latest_per_agent_worktree", "worktree_path = $key COLLATE NOCASE",
                RepositoryLocator.NormalizePath(worktreePath));

    private static QueryResult Run(SqliteConnection? connection, IClock clock, string name, string view, string? match, string? key)
    {
        var rows = new List<JsonObject>();
        var skipped = new List<JsonObject>();
        if (connection is not null)
        {
            using var command = connection.CreateCommand();
            command.CommandText = $"""
                SELECT id, template_version, agent, worktree_path, branch, feature, recorded_at FROM {view}
                 WHERE {match ?? "1 = 1"} AND kind <> 'done' AND recorded_at > $threshold
                 ORDER BY agent, worktree_path, feature;
                """;
            if (key is not null)
            {
                command.Parameters.AddWithValue("$key", key);
            }

            command.Parameters.AddWithValue("$threshold", ColonyStore.FormatTime(clock.UtcNow - Expiry(connection, clock.UtcNow)));
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                if (!EventRows.Skip(reader, 0, 1, skipped))
                {
                    rows.Add(new JsonObject
                    {
                        ["event_id"] = reader.GetInt64(0),
                        ["agent"] = reader.GetString(2),
                        ["worktree_path"] = reader.GetString(3),
                        ["branch"] = reader.GetString(4),
                        ["feature"] = reader.IsDBNull(5) ? null : reader.GetString(5),
                        ["last_report_at"] = reader.GetString(6),
                    });
                }
            }
        }

        return new QueryResult(name, rows.Count > 0 ? OnIt : Nobody, rows, skipped);
    }

    /// <summary>The one expiry setting (settings.expiry_minutes).</summary>
    private static TimeSpan Expiry(SqliteConnection connection, DateTimeOffset now)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT value FROM settings WHERE key = 'expiry_minutes';";
        var value = command.ExecuteScalar() as string;
        return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var minutes)
            && double.IsFinite(minutes)
            && minutes > 0
            && minutes < (now - DateTimeOffset.MinValue).TotalMinutes
            ? TimeSpan.FromMinutes(minutes)
            : throw new StoreException($"settings.expiry_minutes is not a positive number: '{value}'");
    }
}
