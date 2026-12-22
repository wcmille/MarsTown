namespace MarsTown.Scene;

/// <summary>
/// The colony center (004 US10, FR-024, hover.png panel 9): a paved square with two back walls and a desk, always on the
/// map at <see cref="Layout.ColonyCenterTile"/>. Roofed when no one is inside; the roof is cut away when someone is, as
/// for an occupied building (FR-007). The map and the sample sheet both draw it through <see cref="Center"/>.
/// </summary>
internal static class ColonyCenterDrawing
{
    internal const string Place = "colony-center";

    private const int WallHeight = 18;
    private const int PlazaLift = 2;

    /// <summary>Where a figure inside the center stands: the middle of its footprint.</summary>
    internal static Point2 Spot(MapFrame frame) => frame.Center(Layout.ColonyCenterTile, Layout.ColonyCenterSize);

    /// <summary>Agents whose presence puts them inside the center now (not walking, not asleep).</summary>
    internal static IEnumerable<AgentView> Inside(ColonyView view) =>
        view.Agents.Where(a => a.Presence.Any(r => r.IsAtWorkAt(Place)));

    internal static MapObject Center(ColonyView view, MapFrame frame)
    {
        var tile = Layout.ColonyCenterTile;
        const int size = Layout.ColonyCenterSize;
        var o = new MapObject(frame, Place, Place, tile, size);
        var floor = o.Ground;
        o.Body.Polygon("plaza", floor, Fill.Solid, Palette.Plaza, Palette.Edge);
        var middle = floor.Min(p => p.X) + floor.Max(p => p.X);
        foreach (var (a, b) in Shapes.FrontFaces(floor))
        {
            var shade = Palette.Shade(Palette.Plaza, a.X + b.X <= middle ? 70 : 55);
            o.Body.Polygon("plaza_edge", [a, b, b with { Y = b.Y + PlazaLift }, a with { Y = a.Y + PlazaLift }], Fill.Solid, shade, Palette.Edge);
        }

        var high = frame.Diamond(tile, size, WallHeight);
        var occupants = Inside(view).ToList();
        var open = occupants.Count > 0 || view.Anonymous.Any(r => r.IsAtWorkAt(Place));
        if (open)
        {
            // Seen from inside (012 FR-023): the interior panels, baseboard and trim of every cutaway.
            o.Body.BackWalls(floor, WallHeight);
        }
        else
        {
            foreach (var (from, to) in Shapes.BackFaces(floor))
            {
                var shade = Palette.Shade(Palette.Plaza, from.X + to.X <= middle ? 60 : 45);
                o.Body.Polygon("back_wall", Shapes.Face(from, to, 0, WallHeight), Fill.Solid, shade, Palette.Edge);
            }
        }

        var desk = Spot(frame) with { Y = Spot(frame).Y - 10 };
        o.Body.Polygon("desk", [new(desk.X - 12, desk.Y), new(desk.X, desk.Y - 6), new(desk.X + 12, desk.Y), new(desk.X, desk.Y + 6)], Fill.Solid, Palette.CoreLid, Palette.Edge);
        o.Body.Polygon("desk", [new(desk.X - 12, desk.Y), new(desk.X, desk.Y + 6), new(desk.X, desk.Y + 11), new(desk.X - 12, desk.Y + 5)], Fill.Solid, Palette.Shade(Palette.CoreLid, 60), Palette.Edge);
        o.Body.Polygon("desk", [new(desk.X, desk.Y + 6), new(desk.X + 12, desk.Y), new(desk.X + 12, desk.Y + 5), new(desk.X, desk.Y + 11)], Fill.Solid, Palette.Shade(Palette.CoreLid, 45), Palette.Edge);

        if (open)
        {
            o.Body.Polygon("cutaway", high, Fill.Outline, Palette.Cutaway, Palette.Cutaway, dashed: true);
        }
        else
        {
            o.Body.Polygon("roof", high, Fill.Solid, Palette.Shade(Palette.Plaza, 85), Palette.Edge);
        }

        var name = occupants.Any(a => string.Equals(a.Name, "Picard", StringComparison.OrdinalIgnoreCase)) ? "Colony center · Picard" : "Colony center";
        o.Overlay.Label(name, MapFrame.Apex(high).X, MapFrame.Apex(high).Y - Shapes.LabelGap + 8, Palette.LabelBorder, Palette.LabelText);
        return o;
    }
}
