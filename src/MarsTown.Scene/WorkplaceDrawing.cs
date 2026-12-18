namespace MarsTown.Scene;

/// <summary>
/// Feature 014's offices (workplaces.png panels 1a, 1b, 2a, 2b, approved 2026-12-16): the audit office, a box, and the
/// review office, a hexagonal prism, each 2 by 2 tiles with its label. An office is drawn only when a known agent lists
/// its type (FR-010). With an agent working inside, its roof is cut away and its windows are lit, as a feature building's.
/// </summary>
internal static class WorkplaceDrawing
{
    internal const string AuditOffice = "audit-office";
    internal const string ReviewOffice = "review-office";
    internal const int OfficeHeight = 36;

    private const int HexRadiusX = 44;
    private const int HexRadiusY = 22;

    /// <summary>The offices in fixed order, with the agent whose color each takes.</summary>
    private static readonly (string Type, string Label, string Agent, bool Hexagon)[] Offices =
    [
        (AuditOffice, "AUDIT OFFICE", "Scrooge", false),
        (ReviewOffice, "REVIEW OFFICE", "Xavier", true),
    ];

    /// <summary>The offices a known agent lists.</summary>
    internal static IEnumerable<MapObject> Drawn(ColonyView view, MapFrame frame)
    {
        foreach (var (type, label, agent, hexagon) in Offices)
        {
            if (IsDrawn(view, type))
            {
                yield return Office(frame, type, label, Palette.Agent(agent, 0), hexagon, IsOccupied(view, type));
            }
        }
    }

    /// <summary>True when an agent lists <paramref name="type"/> among its workplace types.</summary>
    internal static bool IsDrawn(ColonyView view, string type) => view.Agents.Any(a => a.WorkplaceTypes.Contains(type));

    /// <summary>Where an agent stands in the office of <paramref name="type"/>: the middle of its footprint; null for no office.</summary>
    internal static (Tile Tile, Point2 Feet)? Spot(ColonyView view, MapFrame frame, string? type) =>
        type is not null && Layout.WorkplaceTile(type) is { } tile && IsDrawn(view, type)
            ? (tile, frame.Center(tile, Layout.WorkplaceSize))
            : null;

    /// <summary>The hover text of an office (014 T039): its agent, the audit office as the fallback, and its findings.</summary>
    internal static string? Tooltip(ColonyView view, string objectId)
    {
        const string prefix = "workplace:";
        if (!objectId.StartsWith(prefix, StringComparison.Ordinal))
        {
            return null;
        }

        var type = objectId[prefix.Length..];
        var who = type == AuditOffice ? "Audit office · Scrooge, when no feature building" : "Review office · Xavier";
        return who + FindingsText(view, type);
    }

    /// <summary>What a building's hover text adds (014 T039): " · Scrooge auditing" while he works there, and its findings.</summary>
    internal static string BuildingExtras(ColonyView view, string place)
    {
        var auditing = view.Agents.Any(a => string.Equals(a.Name, "Scrooge", StringComparison.OrdinalIgnoreCase) && a.Presence.Any(r => r.Place == place && r.Animation is not ("walking" or "sleeping")));
        return (auditing ? " · Scrooge auditing" : "") + FindingsText(view, place);
    }

    /// <summary>" · N findings" for a place that lists open findings (014 <c>places[].findings</c>), else nothing; no tag is drawn (A1, FR-017).</summary>
    private static string FindingsText(ColonyView view, string place) =>
        view.Findings.FirstOrDefault(f => f.PlaceId == place) is { } listed
            ? " · " + (listed.Findings.Count == 1 ? "1 finding" : listed.Findings.Count.ToString(System.Globalization.CultureInfo.InvariantCulture) + " findings")
            : "";

    private static bool IsOccupied(ColonyView view, string type) =>
        view.Agents.SelectMany(a => a.Presence).Any(r => r.Place == type && r.Animation is not ("walking" or "sleeping"));

    private static MapObject Office(MapFrame frame, string type, string label, Rgba color, bool hexagon, bool occupied)
    {
        var tile = Layout.WorkplaceTile(type)!.Value;
        var o = new MapObject(frame, "workplace:" + type, "workplace", tile, Layout.WorkplaceSize);
        var colors = new BoxColors(Palette.Shade(color, 85), Palette.Shade(color, 65), Palette.Shade(color, 48), Palette.Edge);
        var roof = hexagon ? Hexagon(frame, tile, OfficeHeight) : frame.Diamond(tile, Layout.WorkplaceSize, OfficeHeight);
        if (occupied)
        {
            OpenOffice(o, hexagon ? Hexagon(frame, tile, 0) : o.Ground, color, hexagon);
            o.Body.Polygon("cutaway", roof, Fill.Outline, Palette.Cutaway, Palette.Cutaway, dashed: true);
        }
        else
        {
            if (hexagon)
            {
                HexagonWalls(o, colors, Palette.Door);
            }
            else
            {
                BoxWalls(o, colors, Palette.Door);
            }

            o.Body.Polygon("office_roof", roof, Fill.Solid, colors.Top, colors.Edge);
        }

        var anchor = LabelAnchor(frame, type);
        o.Overlay.Label(label, anchor.X, anchor.Y, color, Palette.LabelText);
        return o;
    }

    /// <summary>Where the office's label is drawn: the footprint's middle X and its bottom Y above the roof.</summary>
    internal static Point2 LabelAnchor(MapFrame frame, string type)
    {
        var tile = Layout.WorkplaceTile(type)!.Value;
        var roof = type == ReviewOffice ? Hexagon(frame, tile, OfficeHeight) : frame.Diamond(tile, Layout.WorkplaceSize, OfficeHeight);
        return new Point2(frame.Center(tile, Layout.WorkplaceSize).X, roof.Min(p => p.Y) - Shapes.LabelGap + 8);
    }

    /// <summary>
    /// An office with an agent at work (012 FR-022): its floor, its back walls seen from inside (two for the box, the three far
    /// faces for the hexagon) with lit windows on them; no front wall and no roof.
    /// </summary>
    private static void OpenOffice(MapObject o, Point2[] ground, Rgba color, bool hexagon)
    {
        o.Body.Polygon("office_floor", ground, Fill.Solid, Palette.Shade(color, 40), Palette.Edge);
        o.Body.BackWalls(ground, OfficeHeight);
        foreach (var (a, b) in Shapes.BackFaces(ground))
        {
            if (hexagon)
            {
                Window(o, a, b, 1, Palette.Window, den: 3, edge: Palette.InteriorEdge);
            }
            else
            {
                Window(o, a, b, 1, Palette.Window, edge: Palette.InteriorEdge);
                Window(o, a, b, 3, Palette.Window, edge: Palette.InteriorEdge);
            }
        }
    }

    private static void BoxWalls(MapObject o, BoxColors colors, Rgba window)
    {
        o.Body.Walls("office_wall", o.Ground, 0, OfficeHeight, colors, Fill.Solid);
        foreach (var (a, b) in Shapes.FrontFaces(o.Ground))
        {
            Window(o, a, b, 1, window);
            Window(o, a, b, 3, window);
        }
    }

    private static void HexagonWalls(MapObject o, BoxColors colors, Rgba window)
    {
        var low = Hexagon(o.Frame, o.Tile, 0);
        var high = Hexagon(o.Frame, o.Tile, OfficeHeight);
        var center = o.Frame.Center(o.Tile, Layout.WorkplaceSize);
        for (var k = 0; k < low.Length; k++)
        {
            var next = (k + 1) % low.Length;
            if (low[k].X - low[next].X > 1)
            {
                var shade = low[k].X + low[next].X > (2 * center.X) + 2 ? colors.Right : colors.Left;
                o.Body.Polygon("office_wall", [low[k], low[next], high[next], high[k]], Fill.Solid, shade, colors.Edge);
                Window(o, low[next], low[k], 1, window, den: 3);
            }
        }
    }

    /// <summary>A window on the wall from <paramref name="a"/> to <paramref name="b"/>, the <paramref name="slot"/>-th of <paramref name="den"/> parts wide.</summary>
    private static void Window(MapObject o, Point2 a, Point2 b, int slot, Rgba color, int den = 5, Rgba? edge = null)
    {
        Point2[] points =
        [
            Shapes.OnWall(a, b, slot, den, 10), Shapes.OnWall(a, b, slot + 1, den, 10),
            Shapes.OnWall(a, b, slot + 1, den, 24), Shapes.OnWall(a, b, slot, den, 24),
        ];
        o.Body.Polygon("office_window", points, Fill.Solid, color, edge ?? Palette.Edge);
    }
    /// <summary>
    /// The hexagon on the office footprint raised by <paramref name="lift"/>, from its right corner clockwise on screen
    /// (lower half first) at view 0. It is a circle on the ground, so it turns by the view's angle.
    /// </summary>
    private static Point2[] Hexagon(MapFrame frame, Tile tile, int lift)
    {
        var center = frame.Center(tile, Layout.WorkplaceSize);
        return
        [
            .. Enumerable.Range(0, 6).Select(k => (Math.PI * k / 3) + (Math.PI * frame.View / 4)).Select(angle => new Point2(
                center.X + (int)Math.Round(HexRadiusX * Math.Cos(angle)),
                center.Y - lift + (int)Math.Round(HexRadiusY * Math.Sin(angle)))),
        ];
    }
}
