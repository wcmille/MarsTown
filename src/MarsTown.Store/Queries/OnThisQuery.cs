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

    public static QueryResult OnFeature(SqliteConnection? connection, IClock clock, string feature) =>
        Run(connection, clock, "on-feature", "v_latest_per_agent_feature", "feature = $key", feature);

    public static QueryResult InWorktree(SqliteConnection? connection, IClock clock, string worktreePath) =>
        Run(connection, clock, "in-worktree", "v_latest_per_agent_worktree", "worktree_path = $key COLLATE NOCASE",
            RepositoryLocator.NormalizePath(worktreePath));

    private static QueryResult Run(SqliteConnection? connection, IClock clock, string name, string view, string match, string key)
    {
        var rows = new List<JsonObject>();
        if (connection is not null)
        {
            using var command = connection.CreateCommand();
            command.CommandText = $"""
                SELECT agent, worktree_path, branch, feature, recorded_at FROM {view}
                 WHERE {match} AND kind <> 'done' AND recorded_at > $threshold
                 ORDER BY agent, worktree_path, feature;
                """;
            command.Parameters.AddWithValue("$key", key);
            command.Parameters.AddWithValue("$threshold", ColonyStore.FormatTime(clock.UtcNow - Expiry(connection)));
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                rows.Add(new JsonObject
                {
                    ["agent"] = reader.GetString(0),
                    ["worktree_path"] = reader.GetString(1),
                    ["branch"] = reader.GetString(2),
                    ["feature"] = reader.IsDBNull(3) ? null : reader.GetString(3),
                    ["last_report_at"] = reader.GetString(4),
                });
            }
        }

        return new QueryResult(name, rows.Count > 0 ? OnIt : Nobody, rows, []);
    }

    /// <summary>The one expiry setting (settings.expiry_minutes).</summary>
    private static TimeSpan Expiry(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT value FROM settings WHERE key = 'expiry_minutes';";
        var value = command.ExecuteScalar() as string;
        return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var minutes) && minutes > 0
            ? TimeSpan.FromMinutes(minutes)
            : throw new StoreException($"settings.expiry_minutes is not a positive number: '{value}'");
    }
}
