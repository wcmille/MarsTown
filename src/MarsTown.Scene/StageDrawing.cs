namespace MarsTown.Scene;

/// <summary>
/// Feature 012 stages before and at the start of work: the flat blueprint, the hologram box (docs/mockups/2026-12-16/stages.png;
/// the task tags it shows were removed by the 2026-12-16 amendment, FR-015) and the survey stakes that mark a spec cleared for construction (FR-006,
/// FR-007). The scene draws the status line as the model gives it and never decides it; Planned and In progress clear
/// a spec until its last task is done.
/// </summary>
internal static class StageDrawing
{
    private const int StakeHeight = 10;
    private const int GridCells = 3;

    /// <summary>A feature without tasks whose stage is blueprint: drawn flat on the ground (012 FR-003).</summary>
    internal static bool IsFlat(FeatureView f) =>
        f.PlaceholderHeight && string.Equals(f.Stage, "blueprint", StringComparison.OrdinalIgnoreCase);

    /// <summary>Planned or In progress, ignoring case (DECIDED 2026-12-16); any other status, or none, is not cleared.</summary>
    internal static bool IsCleared(FeatureView f) =>
        string.Equals(f.Status, "Planned", StringComparison.OrdinalIgnoreCase) || string.Equals(f.Status, "In progress", StringComparison.OrdinalIgnoreCase);

    internal static bool HasStakes(FeatureView f) => IsCleared(f) && !FinishDrawing.IsFinished(f);

    /// <summary>The blueprint: a dashed outline of the footprint on the ground, with no walls, roof or floors.</summary>
    /// <remarks>It has no roof, so an agent inside is drawn on it with no cutaway (012 FR-008).</remarks>
    internal static void BlueprintOverlay(MapObject o) =>
        o.Body.Polygon("blueprint", BuildingDrawing.Body(o), Fill.Outline, Palette.Blueprint, Palette.Blueprint, dashed: true);

    /// <summary>The grid on a cleared flat blueprint: faint lines splitting the footprint into 3 by 3 cells.</summary>
    internal static void BlueprintGrid(MapObject o)
    {
        var d = BuildingDrawing.Body(o);
        for (var k = 1; k < GridCells; k++)
        {
            o.Body.Line("blueprint_grid", Shapes.OnWall(d[0], d[1], k, GridCells, 0), Shapes.OnWall(d[3], d[2], k, GridCells, 0), Palette.BlueprintGrid, faint: true);
            o.Body.Line("blueprint_grid", Shapes.OnWall(d[0], d[3], k, GridCells, 0), Shapes.OnWall(d[1], d[2], k, GridCells, 0), Palette.BlueprintGrid, faint: true);
        }
    }

    /// <summary>The hologram: one outline floor with a plain edge and an outline top; it has no roof to cut away (012 FR-008).</summary>
    internal static void HologramBox(MapObject o, int height)
    {
        var holo = new BoxColors(Palette.Hologram, Palette.Hologram, Palette.Hologram, Palette.Hologram);
        o.Body.Walls("floor_hologram", BuildingDrawing.Body(o), 0, height, holo, Fill.Outline);
        o.Body.Top("floor_hologram", BuildingDrawing.Body(o), height, holo, Fill.Outline);
    }

    /// <summary>
    /// Stakes with a small flag at the footprint corners. The back corner is drawn before the building, which hides it when
    /// tall; the other three after it (<paramref name="front"/>).
    /// </summary>
    internal static void Stakes(MapObject o, bool front)
    {
        var corners = o.Ground;
        var middle = corners.Min(p => p.Y) + corners.Max(p => p.Y);
        foreach (var foot in corners.Where(p => (2 * p.Y < middle - 2) != front))
        {
            var tip = foot with { Y = foot.Y - StakeHeight };
            o.Body.Line("stake", foot, tip, Palette.Stake);
            o.Body.Polygon("stake_flag", [tip, new(tip.X + 6, tip.Y + 2), new(tip.X, tip.Y + 4)], Fill.Solid, Palette.StakeFlag, Palette.StakeFlag);
        }
    }
}
