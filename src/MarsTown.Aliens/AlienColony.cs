using System.Text.Json.Nodes;

namespace MarsTown.Aliens;

/// <summary>
/// The aliens of every worktree, ordered by their first event, Floyd's hunt state, the worktrees whose game test run
/// is unreadable, and the tests of the active aliens (data-model.md AlienColony).
/// </summary>
public sealed record AlienColony(
    IReadOnlyList<Alien> Aliens,
    FloydState Floyd,
    IReadOnlyList<WorktreeKey> StaleWorktrees,
    IReadOnlySet<string> TrackedTests)
{
    public static AlienColony Empty { get; } = new([], FloydState.Home, [], new HashSet<string>(StringComparer.Ordinal));

    /// <summary>The number the site's label shows: open and wounded aliens.</summary>
    public int OpenWoundedCount => Aliens.Count(a => a.IsActive);

    /// <summary>The whole colony as JSON, every alien with its history; for scenario tests and later features (US4).</summary>
    public JsonObject ToJson() => new()
    {
        ["floyd"] = AlienNames.Of(Floyd),
        ["stale_worktrees"] = new JsonArray([.. StaleWorktrees.Select(k => (JsonNode)new JsonObject { ["worktree"] = k.WorktreePath, ["branch"] = k.Branch })]),
        ["tracked_tests"] = new JsonArray([.. TrackedTests.Order(StringComparer.Ordinal).Select(t => (JsonNode)JsonValue.Create(t))]),
        ["aliens"] = new JsonArray([.. Aliens.Select(a => (JsonNode)ToJson(a))]),
    };

    private static JsonObject ToJson(Alien alien) => new()
    {
        ["id"] = alien.Id,
        ["worktree"] = alien.Worktree.WorktreePath,
        ["branch"] = alien.Worktree.Branch,
        ["source"] = AlienNames.Of(alien.Source),
        ["bug"] = alien.BugId,
        ["description"] = alien.Description,
        ["test"] = alien.Test,
        ["state"] = AlienNames.Of(alien.State),
        ["previous"] = alien.Previous,
        ["stale"] = alien.Stale,
        ["history"] = new JsonArray([.. alien.History.Select(h => (JsonNode)new JsonObject
        {
            ["state"] = AlienNames.Of(h.State),
            ["event_id"] = h.EventId,
            ["recorded_at"] = h.RecordedAt,
        })]),
    };
}
