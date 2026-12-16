namespace MarsTown.Scene;

/// <summary>
/// Feature 012: survey stakes mark a spec cleared for construction (FR-006, FR-007). The scene draws the status line as
/// the model gives it and never decides it; Planned and In progress clear a spec until its last task is done.
/// </summary>
public static partial class SceneBuilder
{
    private const int StakeHeight = 10;
    private const int GridCells = 3;

    /// <summary>Planned or In progress, ignoring case (DECIDED 2026-12-16); any other status, or none, is not cleared.</summary>
    private static bool IsCleared(FeatureView f) =>
        string.Equals(f.Status, "Planned", StringComparison.OrdinalIgnoreCase) || string.Equals(f.Status, "In progress", StringComparison.OrdinalIgnoreCase);

    private static bool HasStakes(FeatureView f) => IsCleared(f) && !FinishDrawing.IsFinished(f);

    /// <summary>The grid on a cleared flat blueprint: faint lines splitting the footprint into 3 by 3 cells.</summary>
    private static void BlueprintGrid(MapObject o)
    {
        var d = Shapes.Diamond(o.Tile, Layout.BuildingSize, 0);
        for (var k = 1; k < GridCells; k++)
        {
            o.Body.Line("blueprint_grid", Shapes.OnWall(d[0], d[1], k, GridCells, 0), Shapes.OnWall(d[3], d[2], k, GridCells, 0), Palette.BlueprintGrid, faint: true);
            o.Body.Line("blueprint_grid", Shapes.OnWall(d[0], d[3], k, GridCells, 0), Shapes.OnWall(d[1], d[2], k, GridCells, 0), Palette.BlueprintGrid, faint: true);
        }
    }

    /// <summary>
    /// Stakes with a small flag at the footprint corners. The back corner is drawn before the building, which hides it when
    /// tall; the other three after it (<paramref name="front"/>).
    /// </summary>
    private static void Stakes(MapObject o, bool front)
    {
        var corners = Shapes.Diamond(o.Tile, Layout.BuildingSize, 0);
        foreach (var foot in front ? corners[1..] : corners[..1])
        {
            var tip = foot with { Y = foot.Y - StakeHeight };
            o.Body.Line("stake", foot, tip, Palette.Stake);
            o.Body.Polygon("stake_flag", [tip, new(tip.X + 6, tip.Y + 2), new(tip.X, tip.Y + 4)], Fill.Solid, Palette.StakeFlag, Palette.StakeFlag);
        }
    }
}
