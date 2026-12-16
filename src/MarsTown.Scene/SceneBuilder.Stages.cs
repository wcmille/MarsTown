namespace MarsTown.Scene;

/// <summary>Feature 012 stages before and at the start of work: the flat blueprint, the hologram box and the task tags (docs/mockups/2026-12-16/stages.png).</summary>
public static partial class SceneBuilder
{
    private const int TagCount = 2;

    /// <summary>A feature without tasks whose stage is blueprint: drawn flat on the ground (012 FR-003).</summary>
    private static bool IsFlat(FeatureView f) =>
        f.PlaceholderHeight && string.Equals(f.Stage, "blueprint", StringComparison.OrdinalIgnoreCase);

    /// <summary>The blueprint: a dashed outline of the footprint on the ground, with no walls, roof or floors.</summary>
    private static void BlueprintOverlay(MapObject o, bool agentInside)
    {
        o.Body.Polygon("blueprint", Shapes.Diamond(o.Tile, BuildingSize, 0), Fill.Outline, Palette.Blueprint, Palette.Blueprint, dashed: true);
        if (agentInside)
        {
            var colors = new BoxColors(Palette.Blueprint, Palette.Blueprint, Palette.Blueprint, Palette.Blueprint);
            Roof(o, 0, colors, Fill.Outline, dashed: true, agentInside);
        }
    }

    /// <summary>The hologram: one outline floor with a plain edge and an outline top; with an agent inside, the cutaway.</summary>
    private static void HologramBox(MapObject o, int height, bool agentInside)
    {
        var holo = new BoxColors(Palette.Hologram, Palette.Hologram, Palette.Hologram, Palette.Hologram);
        o.Body.Walls("floor_hologram", o.Tile, BuildingSize, 0, height, holo, Fill.Outline);
        if (agentInside)
        {
            Roof(o, height, holo, Fill.Outline, dashed: false, agentInside);
            return;
        }

        o.Body.Top("floor_hologram", o.Tile, BuildingSize, height, holo, Fill.Outline);
    }

    /// <summary>Tags T1 and T2 in boxes on the left wall at the lowest floors of a building with tasks and none done (012 FR-015).</summary>
    private static void TaskTags(MapObject o, FeatureView f)
    {
        if (f.PlaceholderHeight || f.TasksDone > 0 || f.TasksRemaining <= 0)
        {
            return;
        }

        var ground = Shapes.Diamond(o.Tile, BuildingSize, 0);
        var count = Math.Min(TagCount, f.TasksRemaining);
        for (var k = 0; k < count; k++)
        {
            // T1 nearer the front corner and lower, T2 further back and one floor up, as stages.png shows.
            var at = OnWall(ground[3], ground[2], 7 - (4 * k), 10, (k * FloorHeight) + (FloorHeight / 2));
            var text = "T" + (k + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
            var (width, height) = BitmapFont.Measure(text, 1);
            var left = at.X - (width / 2) - 2;
            var top = at.Y - (height / 2) - 2;
            o.Body.Polygon("task_tag_box", Rect(left, top, width + 4, height + 4), Fill.Solid, Palette.LabelBox, Palette.Hologram);
            o.Body.Text("task_tag", text, new Point2(left + 2, top + 2), 1, Palette.Hologram);
        }
    }

    /// <summary>The point <paramref name="num"/>/<paramref name="den"/> of the way from <paramref name="a"/> to <paramref name="b"/>, raised by <paramref name="up"/> pixels.</summary>
    private static Point2 OnWall(Point2 a, Point2 b, int num, int den, int up) =>
        new(a.X + ((b.X - a.X) * num / den), a.Y + ((b.Y - a.Y) * num / den) - up);
}
