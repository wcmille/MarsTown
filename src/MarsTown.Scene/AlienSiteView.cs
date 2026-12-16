namespace MarsTown.Scene;

/// <summary>One alien shape at the site, as feature 009's contributor writes it (009 contracts/aliens-colony-json.md).</summary>
public sealed record AlienShapeView(string Id, string State, string Posture, bool Stale, string? Source, string? Worktree, string? Branch, int Slot);

/// <summary>
/// The alien site read from the colony JSON's <c>aliens</c> section: Floyd's hunt (<c>home</c>, <c>hunting</c> or
/// <c>at_site</c>), the number of aliens, the label number and at most <see cref="MaxShapes"/> shapes.
/// </summary>
public sealed record AlienSiteView(string Floyd, int Count, int OpenWounded, bool Stale, EquatableArray<AlienShapeView> Shapes)
{
    public const int MaxShapes = 12;
}
