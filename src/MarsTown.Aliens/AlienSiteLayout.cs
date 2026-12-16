using System.Text.Json.Nodes;

namespace MarsTown.Aliens;

/// <summary>How a shape stands: its state told by shape as well as color (FR-009).</summary>
public enum AlienPosture
{
    Upright,
    Tilted,
    Flat,
    Outline,
}

/// <summary>One drawn alien at the site: its slot 0 to 11, left to right, back to front (data-model.md AlienSiteLayout).</summary>
public sealed record AlienShape(string AlienId, AlienState State, AlienPosture Posture, bool Stale, AlienSource Source, WorktreeKey Worktree, int Slot)
{
    public JsonObject ToJson() => new()
    {
        ["id"] = AlienId,
        ["state"] = AlienNames.Of(State),
        ["posture"] = AlienNames.Of(Posture),
        ["stale"] = Stale,
        ["source"] = AlienNames.Of(Source),
        ["worktree"] = Worktree.WorktreePath,
        ["branch"] = Worktree.Branch,
        ["slot"] = Slot,
    };
}

/// <summary>The alien site as the colony JSON carries it (data-model.md AlienSiteView, contracts/aliens-colony-json.md).</summary>
public sealed record AlienSiteView(
    FloydState Floyd,
    int Count,
    int OpenWounded,
    bool Stale,
    IReadOnlyList<AlienShape> Shapes,
    int? CountLabel,
    IReadOnlyList<string> TrackedTests)
{
    /// <summary>The section is written only while an alien exists or Floyd is out (research R15).</summary>
    public bool IsShown => Count > 0 || Floyd != FloydState.Home;

    /// <summary>The <c>aliens</c> section as the contract writes it, keys in a stable order.</summary>
    public JsonObject ToJson() => new()
    {
        ["floyd"] = AlienNames.Of(Floyd),
        ["count"] = Count,
        ["open_wounded"] = OpenWounded,
        ["stale"] = Stale,
        ["shapes"] = new JsonArray([.. Shapes.Select(s => (JsonNode)s.ToJson())]),
        ["tracked_tests"] = new JsonArray([.. TrackedTests.Select(t => (JsonNode)JsonValue.Create(t))]),
    };
}

/// <summary>Turns the aliens into at most <see cref="MaxShapes"/> shapes and the exact count label (FR-016).</summary>
public static class AlienSiteLayout
{
    public const int MaxShapes = 12;

    public static AlienSiteView Build(AlienColony colony)
    {
        ArgumentNullException.ThrowIfNull(colony);
        var shapes = colony.Aliens
            .Select((alien, order) => (alien, order))
            .OrderBy(a => (int)a.alien.State)
            .ThenByDescending(a => a.order)
            .Take(MaxShapes)
            .Select((a, slot) => new AlienShape(a.alien.Id, a.alien.State, PostureOf(a.alien.State), a.alien.Stale, a.alien.Source, a.alien.Worktree, slot))
            .ToList();
        return new AlienSiteView(
            colony.Floyds.Values.Contains(FloydState.AtSite) ? FloydState.AtSite : colony.Floyds.Values.Contains(FloydState.Hunting) ? FloydState.Hunting : FloydState.Home,
            colony.Aliens.Count,
            colony.OpenWoundedCount,
            colony.StaleWorktrees.Count > 0,
            shapes,
            shapes.Count > 0 ? colony.OpenWoundedCount : null,
            [.. colony.TrackedTests.Order(StringComparer.Ordinal)]);
    }

    private static AlienPosture PostureOf(AlienState state) => state switch
    {
        AlienState.Open => AlienPosture.Upright,
        AlienState.Wounded => AlienPosture.Tilted,
        AlienState.Dead => AlienPosture.Flat,
        _ => AlienPosture.Outline,
    };
}

/// <summary>The JSON names of the enums (contracts/aliens-colony-json.md).</summary>
internal static class AlienNames
{
    public static string Of(AlienState state) => state switch
    {
        AlienState.Open => "open",
        AlienState.Wounded => "wounded",
        AlienState.Dead => "dead",
        _ => "closed",
    };

    public static string Of(AlienPosture posture) => posture.ToString().ToLowerInvariant();

    public static string Of(AlienSource source) => source == AlienSource.FloydReport ? "floyd_report" : "failing_test";

    public static string Of(FloydState floyd) => floyd switch
    {
        FloydState.Hunting => "hunting",
        FloydState.AtSite => "at_site",
        _ => "home",
    };
}
