using System.Globalization;

namespace MarsTown.Scene;

/// <summary>
/// Feature 009's alien attack sites (docs/mockups/2026-12-16/aliens.png, approved 2026-12-16): one per Floyd, site k
/// at <see cref="Layout.AlienSiteTile"/>(k). A site is a dashed crater with its count label; each alien stands at its
/// slot and shows its state by posture and marks, never by color alone (FR-009): open upright, wounded tilted with a
/// cross, dead flat with a tick, closed as a dashed outline, stale hatched over the body.
/// </summary>
internal static class AlienDrawing
{
    internal const string AttackSite = "alien-attack-site";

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
    internal static IEnumerable<MapObject> Sites(ColonyView view, MapFrame frame)
    {
        if (view.Alien is not { } alien)
        {
            yield break;
        }

        foreach (var site in alien.Sites)
        {
            var o = new MapObject(frame, $"alien-site:{site.Index.ToString(CultureInfo.InvariantCulture)}", "alien-site", frame.AlienSiteTile(site.Index), Layout.AlienSiteSize);
            Ground(frame, o, site);
            foreach (var shape in site.Shapes)
            {
                o.Body.Items.AddRange(Body(frame, site.Index, shape));
            }

            Attack(frame, o, site);
            Count(o, site);
            if (site.Index == alien.Sites[^1].Index && alien.HiddenSites > 0)
            {
                More(o, alien);
            }

            yield return o;
        }
    }

    /// <summary>Where the shape of <paramref name="slot"/> (0 to 11) stands at site <paramref name="siteIndex"/>: its feet.</summary>
    internal static Point2 SlotSpot(MapFrame frame, int siteIndex, int slot)
    {
        var center = SiteCenter(frame, siteIndex);
        var column = slot % SlotColumns;
        var row = slot / SlotColumns;
        return new Point2(center.X + (column * SlotStepX) - (SlotStepX * 3 / 2), center.Y - SlotBackY + (row * SlotStepY));
    }

    /// <summary>Where Floyd stands at site <paramref name="siteIndex"/>: in front of the aliens, on the site.</summary>
    internal static Point2 FloydSpot(MapFrame frame, int siteIndex) => SiteCenter(frame, siteIndex) with { Y = SiteCenter(frame, siteIndex).Y + FloydFrontY };

    private static Point2 SiteCenter(MapFrame frame, int siteIndex)
    {
        var tile = frame.AlienSiteTile(siteIndex);
        return frame.Center(tile, Layout.AlienSiteSize);
    }

    private static void Ground(MapFrame frame, MapObject o, AlienSiteView site)
    {
        o.Body.Polygon("alien_site", o.Ground, Fill.Solid, AlienSiteFill, Palette.Cutaway, dashed: true);
        o.Body.Polygon("alien_crater", Shapes.Ellipse(SiteCenter(frame, site.Index), 92, 40), Fill.Solid, AlienCrater, AlienCrater);
    }

    /// <summary>Red hit lines from Floyd's spot to each open or wounded alien while he is at the site (mockup panel 2).</summary>
    private static void Attack(MapFrame frame, MapObject o, AlienSiteView site)
    {
        if (site.Floyd != "at_site")
        {
            return;
        }

        var floyd = FloydSpot(frame, site.Index);
        foreach (var shape in site.Shapes.Where(s => s.State is "open" or "wounded"))
        {
            var feet = SlotSpot(frame, site.Index, shape.Slot);
            var midHeight = (int)Math.Round(BodyHeight / 2 * AlienLook.Scale(shape.Priority), MidpointRounding.AwayFromZero);
            o.Body.Line("alien_attack", floyd, feet with { Y = feet.Y - midHeight }, AlienHit);
        }
    }

    /// <summary>The bare count of open and wounded aliens in a box above the site, while any shape is drawn (mockup panel 7).</summary>
    private static void Count(MapObject o, AlienSiteView site)
    {
        if (site.Shapes.Count == 0)
        {
            return;
        }

        var text = site.OpenWounded.ToString(CultureInfo.InvariantCulture);
        var top = MapFrame.Apex(o.Ground);
        var (width, height) = BitmapFont.Measure(text, 2);
        o.Overlay.Polygon("alien_count_box", Shapes.Rect(top.X - (width / 2) - 8, top.Y - height - 18, width + 16, height + 10), Fill.Solid, Palette.LabelBox, Palette.Cutaway);
        o.Overlay.Text("alien_count", text, new Point2(top.X - (width / 2), top.Y - height - 13), 2, Palette.LabelText);
    }

    /// <summary>The chip under the last drawn site for the sites past the cap (FR-020, mockup panel 8).</summary>
    private static void More(MapObject o, AlienSitesView alien)
    {
        var sites = alien.HiddenSites == 1 ? "site" : "sites";
        var aliens = alien.HiddenOpenWounded == 1 ? "alien" : "aliens";
        var text = string.Create(CultureInfo.InvariantCulture, $"+{alien.HiddenSites} more {sites} ({alien.HiddenOpenWounded} {aliens})");
        var bottom = MapFrame.Base(o.Ground);
        var (width, height) = BitmapFont.Measure(text, 1);
        o.Overlay.Polygon("alien_more_box", Shapes.Rect(bottom.X - (width / 2) - 6, bottom.Y + 8, width + 12, height + 8), Fill.Solid, Palette.LabelBox, Palette.Cutaway);
        o.Overlay.Text("alien_more", text, new Point2(bottom.X - (width / 2), bottom.Y + 12), 1, Palette.LabelText);
    }

    /// <summary>
    /// One alien's primitives, object <c>alien:&lt;id&gt;</c>, its feet at its slot, drawn at its priority's size about
    /// its feet (018 FR-003) so the grid and Floyd's spot stay where they are.
    /// </summary>
    private static List<Primitive> Body(MapFrame frame, int siteIndex, AlienShapeView shape)
    {
        var s = new Shapes("alien:" + shape.Id, "alien");
        var feet = SlotSpot(frame, siteIndex, shape.Slot);
        var unknown = AlienLook.IsUnknown(shape.Priority);
        switch (shape.Posture)
        {
            case "tilted":
                var tilted = Dome(feet, lean: 0.4);
                s.Polygon("alien_wounded", tilted, Fill.Solid, unknown ? AlienLook.Unknown : AlienWounded, Palette.Edge);
                Eyes(s, feet with { X = feet.X + 4 });
                Cross(s, new Point2(feet.X + 14, feet.Y - BodyHeight - 6));
                Stale(s, shape, tilted);
                break;
            case "flat":
                var flat = Shapes.Ellipse(feet with { Y = feet.Y - 3 }, 14, 3);
                s.Polygon("alien_dead", flat, Fill.Solid, unknown ? AlienLook.Unknown : AlienDead, Palette.Edge);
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
                var body = unknown ? AlienLook.Unknown : AlienOpen;
                s.Polygon("alien_open", upright, Fill.Solid, body, Palette.Edge);
                Eyes(s, feet);
                s.Line("alien_antenna", new Point2(feet.X - 4, feet.Y - BodyHeight + 2), new Point2(feet.X - 6, feet.Y - BodyHeight - 5), body);
                s.Line("alien_antenna", new Point2(feet.X + 4, feet.Y - BodyHeight + 2), new Point2(feet.X + 6, feet.Y - BodyHeight - 5), body);
                Stale(s, shape, upright);
                break;
        }

        var scale = AlienLook.Scale(shape.Priority);
        return [.. s.Items.Select(p => ScaledAbout(p, feet, scale))];
    }

    /// <summary>
    /// <paramref name="primitive"/> with every point moved to <paramref name="scale"/> times its offset from
    /// <paramref name="feet"/>, rounded away from zero; text keeps its font size. Scale 1 leaves it as it was.
    /// </summary>
    private static Primitive ScaledAbout(Primitive primitive, Point2 feet, double scale)
    {
        if (scale == 1)
        {
            return primitive;
        }

        Point2 At(Point2 p) => new(
            feet.X + (int)Math.Round((p.X - feet.X) * scale, MidpointRounding.AwayFromZero),
            feet.Y + (int)Math.Round((p.Y - feet.Y) * scale, MidpointRounding.AwayFromZero));
        return primitive switch
        {
            PolygonPrimitive polygon => polygon with { Points = [.. polygon.Points.Select(At)] },
            LinePrimitive line => line with { From = At(line.From), To = At(line.To) },
            TextPrimitive text => text with { Position = At(text.Position) },
            _ => primitive,
        };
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

    /// <summary>The worktree and branch an alien belongs to and its priority in words, for the hover tooltip; null for any other object.</summary>
    internal static string? Tooltip(ColonyView view, string objectId)
    {
        const string prefix = "alien:";
        if (view.Alien is not { } alien || !objectId.StartsWith(prefix, StringComparison.Ordinal))
        {
            return null;
        }

        var shape = alien.Sites.SelectMany(s => s.Shapes).FirstOrDefault(s => s.Id == objectId[prefix.Length..]);
        if (shape is null)
        {
            return null;
        }

        // 018 FR-009: the priority in words follows the worktree and branch.
        string?[] parts = [shape.Worktree, shape.Worktree is null ? null : shape.Branch, AlienLook.Words(shape.Priority)];
        return string.Join(" · ", parts.OfType<string>());
    }
}
