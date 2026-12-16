using System.Globalization;

namespace MarsTown.Scene;

/// <summary>
/// Feature 009's alien attack sites (docs/mockups/2026-12-16/aliens.png, approved 2026-12-16): one per Floyd, site k
/// at <see cref="Layout.AlienSiteTile"/>(k). A site is a dashed crater with its count label; each alien stands at its
/// slot and shows its state by posture and marks, never by color alone (FR-009): open upright, wounded tilted with a
/// cross, dead flat with a tick, closed as a dashed outline, stale hatched over the body.
/// </summary>
public static partial class SceneBuilder
{
    public const string AlienAttackSite = "alien-attack-site";

    private const int SlotColumns = 4;
    private const int SlotStepX = 36;
    private const int SlotStepY = 24;
    private const int SlotBackY = 26;
    private const int FloydFrontY = 46;
    private const int BodyHalfWidth = 9;
    private const int BodyHeight = 18;

    private static readonly Rgba AlienSiteFill = new(0x2b, 0x18, 0x18);
    private static readonly Rgba AlienCrater = new(0x1c, 0x10, 0x10);
    private static readonly Rgba AlienOpen = new(0x5e, 0xe0, 0x6a);
    private static readonly Rgba AlienWounded = new(0xb6, 0xd8, 0x4a);
    private static readonly Rgba AlienDead = new(0x6e, 0x8f, 0x6a);
    private static readonly Rgba AlienClosed = new(0xe8, 0xee, 0xf6);
    private static readonly Rgba AlienHit = new(0xe8, 0x4a, 0x4a);

    /// <summary>One map object per drawn site; none without an <c>aliens</c> section, so the scene is as before (R15).</summary>
    private static IEnumerable<MapObject> AlienSites(ColonyView view)
    {
        if (view.Alien is not { } alien)
        {
            yield break;
        }

        foreach (var site in alien.Sites)
        {
            var o = new MapObject($"alien-site:{site.Index.ToString(CultureInfo.InvariantCulture)}", "alien-site", Layout.AlienSiteTile(site.Index), Layout.AlienSiteSize);
            AlienGround(o, site);
            foreach (var shape in site.Shapes)
            {
                o.Body.Items.AddRange(AlienBody(site.Index, shape));
            }

            AlienAttack(o, site);
            AlienCount(o, site);
            if (site.Index == alien.Sites[^1].Index && alien.HiddenSites > 0)
            {
                AlienMore(o, alien);
            }

            yield return o;
        }
    }

    /// <summary>Where the shape of <paramref name="slot"/> (0 to 11) stands at site <paramref name="siteIndex"/>: its feet.</summary>
    public static Point2 AlienSlotSpot(int siteIndex, int slot)
    {
        var center = AlienSiteCenter(siteIndex);
        var column = slot % SlotColumns;
        var row = slot / SlotColumns;
        return new Point2(center.X + (column * SlotStepX) - (SlotStepX * 3 / 2), center.Y - SlotBackY + (row * SlotStepY));
    }

    /// <summary>Where Floyd stands at site <paramref name="siteIndex"/>: in front of the aliens, on the site.</summary>
    public static Point2 AlienFloydSpot(int siteIndex) => AlienSiteCenter(siteIndex) with { Y = AlienSiteCenter(siteIndex).Y + FloydFrontY };

    private static Point2 AlienSiteCenter(int siteIndex)
    {
        var tile = Layout.AlienSiteTile(siteIndex);
        var half = Layout.AlienSiteSize / 2;
        return Layout.Project(tile.X + half, tile.Y + half);
    }

    private static void AlienGround(MapObject o, AlienSiteView site)
    {
        o.Body.Polygon("alien_site", Shapes.Diamond(o.Tile, o.Size, 0), Fill.Solid, AlienSiteFill, Palette.Cutaway, dashed: true);
        o.Body.Polygon("alien_crater", Shapes.Ellipse(AlienSiteCenter(site.Index), 92, 40), Fill.Solid, AlienCrater, AlienCrater);
    }

    /// <summary>Red hit lines from Floyd's spot to each open or wounded alien while he is at the site (mockup panel 2).</summary>
    private static void AlienAttack(MapObject o, AlienSiteView site)
    {
        if (site.Floyd != "at_site")
        {
            return;
        }

        var floyd = AlienFloydSpot(site.Index);
        foreach (var shape in site.Shapes.Where(s => s.State is "open" or "wounded"))
        {
            var feet = AlienSlotSpot(site.Index, shape.Slot);
            o.Body.Line("alien_attack", floyd, feet with { Y = feet.Y - (BodyHeight / 2) }, AlienHit);
        }
    }

    /// <summary>The bare count of open and wounded aliens in a box above the site, while any shape is drawn (mockup panel 7).</summary>
    private static void AlienCount(MapObject o, AlienSiteView site)
    {
        if (site.Shapes.Count == 0)
        {
            return;
        }

        var text = site.OpenWounded.ToString(CultureInfo.InvariantCulture);
        var top = Layout.Project(o.Tile.X, o.Tile.Y);
        var (width, height) = BitmapFont.Measure(text, 2);
        o.Overlay.Polygon("alien_count_box", Shapes.Rect(top.X - (width / 2) - 8, top.Y - height - 18, width + 16, height + 10), Fill.Solid, Palette.LabelBox, Palette.Cutaway);
        o.Overlay.Text("alien_count", text, new Point2(top.X - (width / 2), top.Y - height - 13), 2, Palette.LabelText);
    }

    /// <summary>The chip under the last drawn site for the sites past the cap (FR-020, mockup panel 8).</summary>
    private static void AlienMore(MapObject o, AlienSitesView alien)
    {
        var sites = alien.HiddenSites == 1 ? "site" : "sites";
        var text = string.Create(CultureInfo.InvariantCulture, $"+{alien.HiddenSites} more {sites} ({alien.HiddenOpenWounded} aliens)");
        var bottom = Layout.Project(o.Tile.X + o.Size, o.Tile.Y + o.Size);
        var (width, height) = BitmapFont.Measure(text, 1);
        o.Overlay.Polygon("alien_more_box", Shapes.Rect(bottom.X - (width / 2) - 6, bottom.Y + 8, width + 12, height + 8), Fill.Solid, Palette.LabelBox, Palette.Cutaway);
        o.Overlay.Text("alien_more", text, new Point2(bottom.X - (width / 2), bottom.Y + 12), 1, Palette.LabelText);
    }

    /// <summary>One alien's primitives, object <c>alien:&lt;id&gt;</c>, its feet at its slot.</summary>
    private static List<Primitive> AlienBody(int siteIndex, AlienShapeView shape)
    {
        var s = new Shapes("alien:" + shape.Id, "alien");
        var feet = AlienSlotSpot(siteIndex, shape.Slot);
        switch (shape.Posture)
        {
            case "tilted":
                var tilted = Dome(feet, lean: 0.4);
                s.Polygon("alien_wounded", tilted, Fill.Solid, AlienWounded, Palette.Edge);
                Eyes(s, feet with { X = feet.X + 4 });
                Cross(s, new Point2(feet.X + 14, feet.Y - BodyHeight - 6));
                Stale(s, shape, tilted);
                break;
            case "flat":
                var flat = Shapes.Ellipse(feet with { Y = feet.Y - 3 }, 14, 3);
                s.Polygon("alien_dead", flat, Fill.Solid, AlienDead, Palette.Edge);
                s.Text("alien_eyes", "xx", new Point2(feet.X - 5, feet.Y - 11), 1, Palette.Edge);
                s.Line("alien_tick", new Point2(feet.X - 3, feet.Y - 16), new Point2(feet.X, feet.Y - 13), Palette.Done);
                s.Line("alien_tick", new Point2(feet.X, feet.Y - 13), new Point2(feet.X + 6, feet.Y - 20), Palette.Done);
                Stale(s, shape, flat);
                break;
            case "outline":
                s.Polygon("alien_closed", Dome(feet, lean: 0), Fill.Outline, AlienClosed, AlienClosed, dashed: true);
                break;
            default:
                var upright = Dome(feet, lean: 0);
                s.Polygon("alien_open", upright, Fill.Solid, AlienOpen, Palette.Edge);
                Eyes(s, feet);
                s.Line("alien_antenna", new Point2(feet.X - 4, feet.Y - BodyHeight + 2), new Point2(feet.X - 6, feet.Y - BodyHeight - 5), AlienOpen);
                s.Line("alien_antenna", new Point2(feet.X + 4, feet.Y - BodyHeight + 2), new Point2(feet.X + 6, feet.Y - BodyHeight - 5), AlienOpen);
                Stale(s, shape, upright);
                break;
        }

        return s.Items;
    }

    /// <summary>A dome standing on <paramref name="feet"/>; <paramref name="lean"/> shifts each point right by its height.</summary>
    private static Point2[] Dome(Point2 feet, double lean)
    {
        var center = feet with { Y = feet.Y - BodyHeight + BodyHalfWidth };
        var top = Shapes.Ellipse(center, BodyHalfWidth, BodyHalfWidth).Where(p => p.Y <= center.Y).OrderBy(p => p.X).ToList();
        Point2[] dome = [new(feet.X - BodyHalfWidth, feet.Y), .. top, new(feet.X + BodyHalfWidth, feet.Y)];
        return [.. dome.Select(p => p with { X = p.X + (int)Math.Round((feet.Y - p.Y) * lean, MidpointRounding.AwayFromZero) })];
    }

    private static void Eyes(Shapes s, Point2 feet)
    {
        s.Polygon("alien_eye", Shapes.Ellipse(new Point2(feet.X - 3, feet.Y - 9), 2, 2), Fill.Solid, Palette.LabelText, Palette.Edge);
        s.Polygon("alien_eye", Shapes.Ellipse(new Point2(feet.X + 3, feet.Y - 9), 2, 2), Fill.Solid, Palette.LabelText, Palette.Edge);
    }

    /// <summary>The wound mark: a red disc with a white cross (mockup panel 4).</summary>
    private static void Cross(Shapes s, Point2 center)
    {
        s.Polygon("alien_cross", Shapes.Ellipse(center, 6, 6), Fill.Solid, AlienHit, Palette.LabelText);
        s.Polygon("alien_cross", Shapes.Rect(center.X - 1, center.Y - 4, 3, 9), Fill.Solid, Palette.LabelText, Palette.LabelText);
        s.Polygon("alien_cross", Shapes.Rect(center.X - 4, center.Y - 1, 9, 3), Fill.Solid, Palette.LabelText, Palette.LabelText);
    }

    /// <summary>The stale mark: the body hatched over, while the game's latest run is unreadable (FR-014).</summary>
    private static void Stale(Shapes s, AlienShapeView shape, Point2[] body)
    {
        if (shape.Stale)
        {
            s.Polygon("alien_stale", body, Fill.Hatch, Palette.Stale, Palette.Stale);
        }
    }

    /// <summary>The worktree and branch an alien belongs to, for the hover tooltip; null for any other object.</summary>
    internal static string? AlienTooltip(ColonyView view, string objectId)
    {
        const string prefix = "alien:";
        if (view.Alien is not { } alien || !objectId.StartsWith(prefix, StringComparison.Ordinal))
        {
            return null;
        }

        var shape = alien.Sites.SelectMany(s => s.Shapes).FirstOrDefault(s => s.Id == objectId[prefix.Length..]);
        return shape?.Worktree is not string worktree ? null : shape.Branch is string branch ? $"{worktree} · {branch}" : worktree;
    }

    /// <summary>
    /// The standing spot for <paramref name="place"/> when it is the alien attack site and a drawn site has the row's
    /// worktree (ignoring case, FR-021); null otherwise, so the figure stays at its house.
    /// </summary>
    private static End? SiteEnd(ColonyView view, PresenceView row, string? place)
    {
        if (place != AlienAttackSite || row.WorktreePath is null)
        {
            return null;
        }

        var site = view.Alien?.Sites.FirstOrDefault(s => string.Equals(s.Worktree, row.WorktreePath, StringComparison.OrdinalIgnoreCase));
        return site is null ? null : new End(Layout.AlienSiteTile(site.Index), AlienFloydSpot(site.Index), Layout.AlienSiteSize);
    }
}
