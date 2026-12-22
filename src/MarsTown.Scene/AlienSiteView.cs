namespace MarsTown.Scene;

/// <summary>
/// One alien shape at a site, as feature 009's contributor writes it (009 contracts/aliens-colony-json.md), with
/// Floyd's triage of its bug (018): <c>high</c>, <c>medium</c>, <c>low</c> or <c>unknown</c>.
/// </summary>
public sealed record AlienShapeView(string Id, string State, string Posture, bool Stale, string? Source, string? Worktree, string? Branch, int Slot, string Priority = "unknown");

/// <summary>
/// One Floyd's attack site read from the colony JSON's <c>aliens.sites</c>: its index (its tile), worktree and branch,
/// Floyd's hunt (<c>home</c>, <c>hunting</c> or <c>at_site</c>), the number of aliens, the label number and at most
/// <see cref="MaxShapes"/> shapes.
/// </summary>
public sealed record AlienSiteView(int Index, string Worktree, string? Branch, string Floyd, int Count, int OpenWounded, bool Stale, EquatableArray<AlienShapeView> Shapes)
{
    public const int MaxShapes = 12;
}

/// <summary>The alien sites: at most <see cref="MaxSites"/> drawn, the totals, and the sites past the cap (FR-020).</summary>
public sealed record AlienSitesView(int Count, int OpenWounded, bool Stale, EquatableArray<AlienSiteView> Sites, int HiddenSites, int HiddenOpenWounded)
{
    public const int MaxSites = 6;
}
