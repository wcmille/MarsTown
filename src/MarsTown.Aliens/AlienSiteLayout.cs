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
public sealed record AlienShape(
    string AlienId,
    AlienState State,
    AlienPosture Posture,
    bool Stale,
    AlienSource Source,
    WorktreeKey Worktree,
    int Slot,
    AlienPriority Priority = AlienPriority.Unknown)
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
        ["priority"] = AlienNames.Of(Priority),
    };
}


/// <summary>One Floyd's attack site as the colony JSON carries it (data-model.md AlienSiteView, contracts/aliens-colony-json.md).</summary>
public sealed record AlienSiteView(
    int Index,
    string WorktreePath,
    string Branch,
    FloydState Floyd,
    int Count,
    int OpenWounded,
    bool Stale,
    IReadOnlyList<AlienShape> Shapes,
    int? CountLabel)
{
    /// <summary>One entry of <c>sites</c>, keys in a stable order.</summary>
    public JsonObject ToJson() => new()
    {
        ["index"] = Index,
        ["worktree"] = WorktreePath,
        ["branch"] = Branch,
        ["floyd"] = AlienNames.Of(Floyd),
        ["count"] = Count,
        ["open_wounded"] = OpenWounded,
        ["stale"] = Stale,
        ["shapes"] = new JsonArray([.. Shapes.Select(s => (JsonNode)s.ToJson())]),
    };
}

/// <summary>Every listed site: at most <see cref="AlienSiteLayout.MaxSites"/> drawn, the totals and the hidden rest (FR-016, FR-020).</summary>
public sealed record AlienSitesView(
    int Count,
    int OpenWounded,
    bool Stale,
    IReadOnlyList<AlienSiteView> Sites,
    int HiddenSites,
    int HiddenOpenWounded,
    IReadOnlyList<string> TrackedTests)
{
    /// <summary>The section is written only while a site is listed (research R15).</summary>
    public bool IsShown => Sites.Count > 0;

    /// <summary>The <c>aliens</c> section as the contract writes it, keys in a stable order.</summary>
    public JsonObject ToJson() => new()
    {
        ["count"] = Count,
        ["open_wounded"] = OpenWounded,
        ["stale"] = Stale,
        ["hidden_sites"] = HiddenSites,
        ["hidden_open_wounded"] = HiddenOpenWounded,
        ["sites"] = new JsonArray([.. Sites.Select(s => (JsonNode)s.ToJson())]),
        ["tracked_tests"] = new JsonArray([.. TrackedTests.Select(t => (JsonNode)JsonValue.Create(t))]),
    };
}

/// <summary>Turns each site's aliens into at most <see cref="MaxShapes"/> shapes and its exact count label, for at most <see cref="MaxSites"/> sites.</summary>
public static class AlienSiteLayout
{
    public const int MaxShapes = 12;

    public const int MaxSites = 6;

    public static AlienSitesView Build(AlienColony colony)
    {
        ArgumentNullException.ThrowIfNull(colony);
        var sites = colony.Sites.Select(s => Site(s, colony.StaleWorktrees)).ToList();
        var hidden = sites.Skip(MaxSites).ToList();
        return new AlienSitesView(
            sites.Sum(s => s.Count),
            sites.Sum(s => s.OpenWounded),
            sites.Any(s => s.Stale),
            [.. sites.Take(MaxSites)],
            hidden.Count,
            hidden.Sum(s => s.OpenWounded),
            [.. colony.TrackedTests.Order(StringComparer.Ordinal)]);
    }

    /// <summary>One site: at most 12 shapes, open, wounded, dead, closed, newest first inside each, and its label.</summary>
    private static AlienSiteView Site(AlienSite site, IReadOnlyList<WorktreeKey> stale)
    {
        var shapes = site.Aliens
            .Select((alien, order) => (alien, order))
            .OrderBy(a => (int)a.alien.State)
            .ThenByDescending(a => a.order)
            .Take(MaxShapes)
            .Select((a, slot) => new AlienShape(a.alien.Id, a.alien.State, PostureOf(a.alien.State), a.alien.Stale, a.alien.Source, a.alien.Worktree, slot, a.alien.Priority))
            .ToList();
        return new AlienSiteView(
            site.Index,
            site.WorktreePath,
            site.Branch,
            site.Floyd,
            site.Aliens.Count + site.LandedBodies,
            site.OpenWoundedCount,
            stale.Any(k => WorktreeKey.SamePath(k.WorktreePath, site.WorktreePath)),
            shapes,
            shapes.Count > 0 ? site.OpenWoundedCount : null);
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

    public static string Of(AlienPriority priority) => priority switch
    {
        AlienPriority.High => "high",
        AlienPriority.Medium => "medium",
        AlienPriority.Low => "low",
        _ => "unknown",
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
