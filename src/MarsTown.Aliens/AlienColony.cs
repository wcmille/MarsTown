using System.Text.Json.Nodes;

namespace MarsTown.Aliens;

/// <summary>
/// The aliens of every worktree, ordered by their first event, the hunt state of each Floyd (one per worktree path,
/// compared ignoring case), the worktrees whose game test run is unreadable, and the tests of the active aliens
/// (data-model.md AlienColony).
/// </summary>
public sealed record AlienColony(
    IReadOnlyList<Alien> Aliens,
    IReadOnlyDictionary<string, FloydState> Floyds,
    IReadOnlyList<WorktreeKey> StaleWorktrees,
    IReadOnlySet<string> TrackedTests)
{
    public static AlienColony Empty { get; } = new([], new Dictionary<string, FloydState>(StringComparer.OrdinalIgnoreCase), [], new HashSet<string>(StringComparer.Ordinal));

    /// <summary>The listed attack sites, one per Floyd (worktree path), in path order (data-model.md AlienSite).</summary>
    public IReadOnlyList<AlienSite> Sites { get; init; } = [];

    /// <summary>Warnings raised while projecting events (for example, an <c>alien_closed</c> event that matched no open alien).</summary>
    public IReadOnlyList<string> Warnings { get; init; } = [];

    /// <summary>The hunt state of the Floyd of <paramref name="worktreePath"/> (compared ignoring case).</summary>
    public FloydState FloydOf(string worktreePath) =>
        Floyds.FirstOrDefault(f => WorktreeKey.SamePath(f.Key, worktreePath)).Value;

    /// <summary>The number the site's label shows: open and wounded aliens.</summary>
    public int OpenWoundedCount => Aliens.Count(a => a.IsActive);

    /// <summary>The whole colony as JSON, every alien with its history; for scenario tests and later features (US4).</summary>
    public JsonObject ToJson()
    {
        var json = new JsonObject
        {
            ["floyds"] = new JsonArray([.. Floyds.OrderBy(f => f.Key, StringComparer.Ordinal).Select(f => (JsonNode)new JsonObject { ["worktree"] = f.Key, ["floyd"] = AlienNames.Of(f.Value) })]),
            ["stale_worktrees"] = new JsonArray([.. StaleWorktrees.Select(k => (JsonNode)new JsonObject { ["worktree"] = k.WorktreePath, ["branch"] = k.Branch })]),
            ["tracked_tests"] = new JsonArray([.. TrackedTests.Order(StringComparer.Ordinal).Select(t => (JsonNode)JsonValue.Create(t))]),
            ["aliens"] = new JsonArray([.. Aliens.Select(a => (JsonNode)ToJson(a))]),
        };
        if (Warnings.Count > 0)
        {
            json["warnings"] = new JsonArray([.. Warnings.Select(w => (JsonNode)JsonValue.Create(w))]);
        }

        return json;
    }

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
        ["fix_commit"] = alien.FixCommit,
        ["stale"] = alien.Stale,
        ["priority"] = AlienNames.Of(alien.Priority),
        ["history"] = new JsonArray([.. alien.History.Select(h => (JsonNode)new JsonObject
        {
            ["state"] = AlienNames.Of(h.State),
            ["event_id"] = h.EventId,
            ["recorded_at"] = h.RecordedAt,
        })]),
    };
}
