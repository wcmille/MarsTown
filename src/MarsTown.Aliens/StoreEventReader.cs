using System.Text.Json.Nodes;
using MarsTown.Store;

namespace MarsTown.Aliens;

/// <summary>
/// Reads the events the alien projection needs from the colony store, oldest first (contracts/aliens-library.md):
/// Floyd's <c>started</c> and <c>done</c>, and every <c>bug_found</c>, <c>test_result</c> and <c>alien_closed</c>.
/// Rows of a newer template version are skipped by the store. A store that cannot be read gives no rows.
/// </summary>
public static class StoreEventReader
{
    /// <summary>The agent whose hunts the aliens show (plan A1).</summary>
    public const string Floyd = "Floyd";

    private static readonly HistoryFilter[] Filters =
    [
        new() { Agent = Floyd, Kind = "started" },
        new() { Agent = Floyd, Kind = "done" },
        new() { Kind = "bug_found" },
        new() { Kind = "test_result" },
        new() { Kind = "alien_closed" },
    ];

    public static IReadOnlyList<EventRow> Read(ColonyStore store)
    {
        ArgumentNullException.ThrowIfNull(store);
        try
        {
            return [.. Filters.SelectMany(f => store.History(f).Rows).Select(ToRow).OrderBy(r => r.Id)];
        }
        catch (StoreException)
        {
            return [];
        }
    }

    private static EventRow ToRow(JsonObject row) => new(
        row["event_id"]!.GetValue<long>(),
        row["recorded_at"]!.GetValue<string>(),
        row["worktree_path"]!.GetValue<string>(),
        row["branch"]!.GetValue<string>(),
        (int)row["template_version"]!.GetValue<long>(),
        row["actor"]!.GetValue<string>(),
        row["agent"]!.GetValue<string>(),
        row["kind"]!.GetValue<string>(),
        row["feature"]?.GetValue<string>(),
        row["message"]?.GetValue<string>(),
        row["detail"] as JsonObject);
}
