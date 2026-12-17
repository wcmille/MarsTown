namespace MarsTown.Scene;

/// <summary>
/// The open building (012 US4 sc.3, FR-021, FR-023): with an agent inside, a roofed building draws its interior floor and
/// its two back walls, seen from inside, in the interior palette with the same floor kinds as its outside, and no front
/// wall and no roof. The dashed cut edge is drawn last by <see cref="BuildingBody"/>.
/// </summary>
internal static partial class BuildingDrawing
{
    private static void DrawOpen(MapObject o, (int Solid, int Tentative, int Outline) floors)
    {
        var (solid, tentative, outline) = floors;
        var ground = Body(o);
        o.Body.Polygon("cutaway_floor", ground, Fill.Solid, Palette.CutawayFloor, Palette.Edge);
        if (solid > 0)
        {
            o.Body.BackWalls(ground, 0, solid * Layout.FloorHeight, Fill.Solid);
        }

        if (tentative > 0)
        {
            o.Body.BackWalls(ground, solid * Layout.FloorHeight, tentative * Layout.FloorHeight, Fill.Solid, dashed: true);
        }

        if (outline > 0)
        {
            o.Body.BackWalls(ground, (solid + tentative) * Layout.FloorHeight, outline * Layout.FloorHeight, Fill.Outline);
        }

        o.Body.BackStrips(ground, (solid + tentative + outline) * Layout.FloorHeight);
        for (var floor = 1; floor < solid + tentative + outline; floor++)
        {
            var at = Body(o, floor * Layout.FloorHeight);
            var tentativeFloor = floor > solid && floor <= solid + tentative;
            o.Body.Line("floor_line", at[3], at[0], Palette.InteriorFloorLine, dashed: tentativeFloor, faint: true);
            o.Body.Line("floor_line", at[0], at[1], Palette.InteriorFloorLine, dashed: tentativeFloor, faint: true);
        }
    }
}
