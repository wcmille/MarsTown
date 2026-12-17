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
    internal static Point2 Spot => Layout.Project(Layout.ColonyCenterTile.X + 1, Layout.ColonyCenterTile.Y + 1);

    /// <summary>Agents whose presence puts them inside the center now (not walking, not asleep).</summary>
    internal static IEnumerable<AgentView> Inside(ColonyView view) =>
        view.Agents.Where(a => a.Presence.Any(r => r.Place == Place && r.Animation is not ("walking" or "sleeping")));

    internal static MapObject Center(ColonyView view)
    {
        var tile = Layout.ColonyCenterTile;
        const int size = Layout.ColonyCenterSize;
        var o = new MapObject(Place, Place, tile, size);
        var floor = Shapes.Diamond(tile, size, 0);
        o.Body.Polygon("plaza", floor, Fill.Solid, Palette.Plaza, Palette.Edge);
        o.Body.Polygon("plaza_edge", [floor[3], floor[2], floor[2] with { Y = floor[2].Y + PlazaLift }, floor[3] with { Y = floor[3].Y + PlazaLift }], Fill.Solid, Palette.Shade(Palette.Plaza, 70), Palette.Edge);
        o.Body.Polygon("plaza_edge", [floor[2], floor[1], floor[1] with { Y = floor[1].Y + PlazaLift }, floor[2] with { Y = floor[2].Y + PlazaLift }], Fill.Solid, Palette.Shade(Palette.Plaza, 55), Palette.Edge);

        var high = Shapes.Diamond(tile, size, WallHeight);
        var occupants = Inside(view).ToList();
        if (occupants.Count > 0)
        {
            // Seen from inside (012 FR-023): the interior panels, baseboard and trim of every cutaway.
            o.Body.BackWalls(floor, WallHeight);
        }
        else
        {
            o.Body.Polygon("back_wall", [floor[3], floor[0], high[0], high[3]], Fill.Solid, Palette.Shade(Palette.Plaza, 60), Palette.Edge);
            o.Body.Polygon("back_wall", [floor[0], floor[1], high[1], high[0]], Fill.Solid, Palette.Shade(Palette.Plaza, 45), Palette.Edge);
        }

        var desk = Spot with { Y = Spot.Y - 10 };
        o.Body.Polygon("desk", [new(desk.X - 12, desk.Y), new(desk.X, desk.Y - 6), new(desk.X + 12, desk.Y), new(desk.X, desk.Y + 6)], Fill.Solid, Palette.CoreLid, Palette.Edge);
        o.Body.Polygon("desk", [new(desk.X - 12, desk.Y), new(desk.X, desk.Y + 6), new(desk.X, desk.Y + 11), new(desk.X - 12, desk.Y + 5)], Fill.Solid, Palette.Shade(Palette.CoreLid, 60), Palette.Edge);
        o.Body.Polygon("desk", [new(desk.X, desk.Y + 6), new(desk.X + 12, desk.Y), new(desk.X + 12, desk.Y + 5), new(desk.X, desk.Y + 11)], Fill.Solid, Palette.Shade(Palette.CoreLid, 45), Palette.Edge);

        if (occupants.Count > 0)
        {
            o.Body.Polygon("cutaway", high, Fill.Outline, Palette.Cutaway, Palette.Cutaway, dashed: true);
        }
        else
        {
            o.Body.Polygon("roof", high, Fill.Solid, Palette.Shade(Palette.Plaza, 85), Palette.Edge);
        }

        var name = occupants.Any(a => string.Equals(a.Name, "Picard", StringComparison.OrdinalIgnoreCase)) ? "Colony center · Picard" : "Colony center";
        o.Overlay.Label(name, high[0].X, high.Min(p => p.Y) - Shapes.LabelGap + 8, Palette.LabelBorder, Palette.LabelText);
        return o;
    }
}
