using System.Globalization;

namespace MarsTown.Scene;

/// <summary>
/// Feature 012 stages before and at the start of work: the flat blueprint, the hologram box, the task tags
/// (docs/mockups/2026-12-16/stages.png) and the survey stakes that mark a spec cleared for construction (FR-006,
/// FR-007). The scene draws the status line as the model gives it and never decides it; Planned and In progress clear
/// a spec until its last task is done.
/// </summary>
internal static class StageDrawing
{
    private const int TagCount = 2;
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
        o.Body.Polygon("blueprint", Shapes.Diamond(o.Tile, Layout.BuildingSize, 0), Fill.Outline, Palette.Blueprint, Palette.Blueprint, dashed: true);

    /// <summary>The grid on a cleared flat blueprint: faint lines splitting the footprint into 3 by 3 cells.</summary>
    internal static void BlueprintGrid(MapObject o)
    {
        var d = Shapes.Diamond(o.Tile, Layout.BuildingSize, 0);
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
        o.Body.Walls("floor_hologram", o.Tile, Layout.BuildingSize, 0, height, holo, Fill.Outline);
        o.Body.Top("floor_hologram", o.Tile, Layout.BuildingSize, height, holo, Fill.Outline);
    }

    /// <summary>Tags T1 and T2 in boxes on the left wall at the lowest floors of a building with tasks and none done (012 FR-015).</summary>
    internal static void TaskTags(MapObject o, FeatureView f)
    {
        if (f.PlaceholderHeight || f.TasksDone > 0 || f.TasksRemaining <= 0)
        {
            return;
        }

        var ground = Shapes.Diamond(o.Tile, Layout.BuildingSize, 0);
        var count = Math.Min(TagCount, f.TasksRemaining);
        for (var k = 0; k < count; k++)
        {
            // T1 nearer the front corner and lower, T2 further back and one floor up, as stages.png shows.
            var at = Shapes.OnWall(ground[3], ground[2], 7 - (4 * k), 10, (k * Layout.FloorHeight) + (Layout.FloorHeight / 2));
            var text = "T" + (k + 1).ToString(CultureInfo.InvariantCulture);
            var (width, height) = BitmapFont.Measure(text, 1);
            var left = at.X - (width / 2) - 2;
            var top = at.Y - (height / 2) - 2;
            o.Body.Polygon("task_tag_box", Shapes.Rect(left, top, width + 4, height + 4), Fill.Solid, Palette.LabelBox, Palette.Hologram);
            o.Body.Text("task_tag", text, new Point2(left + 2, top + 2), 1, Palette.Hologram);
        }
    }

    /// <summary>
    /// Stakes with a small flag at the footprint corners. The back corner is drawn before the building, which hides it when
    /// tall; the other three after it (<paramref name="front"/>).
    /// </summary>
    internal static void Stakes(MapObject o, bool front)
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
