using System.Globalization;

namespace MarsTown.Scene;

/// <summary>Feature buildings: floors, roof or cutaway, label, progress bar and stale mark.</summary>
public static partial class SceneBuilder
{
    private const int BuildingSize = 2;

    /// <summary>
    /// Solid and outline floors (FR-003): one floor per task up to the cap; above it the solid part is
    /// cap x done / total, rounded down (docs/mockups/README.md). A feature without tasks has neither.
    /// </summary>
    public static (int Solid, int Outline) Floors(int done, int remaining)
    {
        done = Math.Max(0, done);
        var total = done + Math.Max(0, remaining);
        if (total <= FloorCap)
        {
            return (done, total - done);
        }

        var solid = (int)((long)FloorCap * done / total);
        return (solid, FloorCap - solid);
    }

    private static IEnumerable<MapObject> Buildings(ColonyView view, HashSet<int> occupied)
    {
        var features = view.Features;
        var names = features.Select(f => Layout.Shorten(BuildingName(f), MaxLabelChars).Text).ToList();
        var labels = Layout.UniqueLabels(names);
        for (var i = 0; i < features.Count; i++)
        {
            yield return Building(features[i], labels[i], i, occupied.Contains(i), Staleness.IsFeatureStale(view, features[i]));
        }
    }

    /// <summary>A building's label without shortening, as the hover tooltip shows it.</summary>
    public static string FullLabel(FeatureView feature)
    {
        ArgumentNullException.ThrowIfNull(feature);
        return BuildingName(feature) + TaskCount(feature);
    }

    /// <summary>" · N tasks" with the true count, or nothing for a feature without tasks.</summary>
    private static string TaskCount(FeatureView f)
    {
        var total = f.TasksDone + f.TasksRemaining;
        return f.PlaceholderHeight || total == 0 ? "" : $" · {total} {(total == 1 ? "task" : "tasks")}";
    }

    private static string BuildingName(FeatureView f)
    {
        var number = f.Number is int n ? n.ToString("000", CultureInfo.InvariantCulture) : f.Id ?? "?";
        return f.Name is null ? number : $"{number} {f.Name}";
    }

    private static MapObject Building(FeatureView feature, string label, int index, bool agentInside, bool stale)
    {
        var id = "building:" + (feature.Id ?? index.ToString(CultureInfo.InvariantCulture));
        var o = new MapObject(id, "building", Layout.BuildingTile(index), BuildingSize);
        var (solid, outline) = feature.PlaceholderHeight ? (0, 0) : Floors(feature.TasksDone, feature.TasksRemaining);
        var height = solid + outline == 0 ? PlaceholderFloors * FloorHeight : (solid + outline) * FloorHeight;
        if (solid + outline == 0)
        {
            var blueprint = new BoxColors(Palette.Blueprint, Palette.Blueprint, Palette.Blueprint, Palette.Blueprint);
            o.Body.Walls("floor_placeholder", o.Tile, BuildingSize, 0, height, blueprint, Fill.Outline, dashed: true);
            Roof(o, height, blueprint, Fill.Outline, dashed: true, agentInside);
        }
        else
        {
            DrawFloors(o, solid, outline, agentInside);
        }

        var roofTop = Shapes.Diamond(o.Tile, BuildingSize, height)[0];
        var text = label + TaskCount(feature);
        o.Overlay.Label(text, roofTop.X, roofTop.Y - LabelGap, Palette.LabelBorder, Palette.LabelText);
        ProgressBar(o.Overlay, feature.Progress, roofTop.X, roofTop.Y - LabelGap + 4);
        if (stale)
        {
            StaleMark(o, height, new Point2(roofTop.X, roofTop.Y + 12));
        }

        return o;
    }

    private static void DrawFloors(MapObject o, int solid, int outline, bool agentInside)
    {
        var solidColors = new BoxColors(Palette.BuildingTop, Palette.BuildingLeft, Palette.BuildingRight, Palette.Edge);
        var holoColors = new BoxColors(Palette.Hologram, Palette.Hologram, Palette.Hologram, Palette.Hologram);
        var solidHeight = solid * FloorHeight;
        var total = (solid + outline) * FloorHeight;
        if (solid > 0)
        {
            o.Body.Walls("floor_solid", o.Tile, BuildingSize, 0, solidHeight, solidColors, Fill.Solid);
            if (outline > 0)
            {
                o.Body.Top("floor_solid", o.Tile, BuildingSize, solidHeight, solidColors, Fill.Solid);
            }
        }

        if (outline > 0)
        {
            o.Body.Walls("floor_outline", o.Tile, BuildingSize, solidHeight, outline * FloorHeight, holoColors, Fill.Outline);
        }

        for (var floor = 1; floor < solid + outline; floor++)
        {
            var at = Shapes.Diamond(o.Tile, BuildingSize, floor * FloorHeight);
            var color = floor < solid ? Palette.FloorLineSolid : Palette.FloorLineOutline;
            o.Body.Line("floor_line", at[3], at[2], color, faint: true);
            o.Body.Line("floor_line", at[2], at[1], color, faint: true);
        }

        var roof = outline > 0 ? holoColors : solidColors;
        Roof(o, total, roof, outline > 0 ? Fill.Outline : Fill.Solid, dashed: false, agentInside);
    }

    /// <summary>The roof, or with an agent inside the cutaway placeholder: an open, dashed roof line (FR-007).</summary>
    private static void Roof(MapObject o, int height, BoxColors colors, Fill fill, bool dashed, bool agentInside)
    {
        if (agentInside)
        {
            o.Body.Polygon("cutaway", Shapes.Diamond(o.Tile, BuildingSize, height), Fill.Outline, Palette.Cutaway, Palette.Cutaway, dashed: true);
            return;
        }

        o.Body.Top("roof", o.Tile, BuildingSize, height, colors, fill, dashed);
    }

    /// <summary>The progress bar draws the model's progress as given (FR-004), with the percent as text.</summary>
    private static void ProgressBar(Shapes s, double progress, int centerX, int top)
    {
        progress = double.IsNaN(progress) ? 0 : Math.Clamp(progress, 0, 1);
        var left = centerX - (ProgressBarWidth / 2);
        s.Polygon("progress_bar", Rect(left - 1, top - 1, ProgressBarWidth + 2, 6), Fill.Solid, Palette.LabelBox, Palette.BarBorder);
        var width = (int)Math.Round(progress * ProgressBarWidth, MidpointRounding.AwayFromZero);
        if (width > 0)
        {
            var color = progress >= 1 ? Palette.Done : Palette.InProgress;
            s.Polygon("progress_fill", Rect(left, top, width, 4), Fill.Solid, color, color);
        }

        var percent = (int)Math.Round(progress * 100, MidpointRounding.AwayFromZero);
        s.Text("progress_text", percent.ToString(CultureInfo.InvariantCulture) + "%", new Point2(left + ProgressBarWidth + 5, top - 2), 1, Palette.PercentText);
    }
}
