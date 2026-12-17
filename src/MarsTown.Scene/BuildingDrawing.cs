using System.Globalization;

namespace MarsTown.Scene;

/// <summary>Feature buildings: floors, roof or cutaway, label, progress bar and stale mark.</summary>
internal static class BuildingDrawing
{
    internal const int PlaceholderFloors = 1;
    internal const int FloorCap = 30;
    internal const int MaxLabelChars = 24;
    internal const int ProgressBarWidth = 40;

    /// <summary>
    /// Solid and outline floors (FR-003): one floor per task up to the cap; above it the solid part is
    /// cap x done / total, rounded down, at least 1 once a task is done and at most 29 until all are (docs/mockups/README.md,
    /// 012 US2). A feature without tasks has neither.
    /// </summary>
    internal static (int Solid, int Outline) Floors(int done, int remaining)
    {
        done = Math.Max(0, done);
        var total = done + Math.Max(0, remaining);
        if (total <= FloorCap)
        {
            return (done, total - done);
        }

        var solid = Scaled(done, total, 0);
        return (solid, FloorCap - solid);
    }

    /// <summary>
    /// Floors for <paramref name="count"/> of <paramref name="total"/> tasks above the cap: cap x count / total rounded down, at
    /// least one more than <paramref name="below"/> once count is above it, and below the cap until every task is counted (012 US2).
    /// </summary>
    private static int Scaled(int count, int total, int below)
    {
        if (count >= total)
        {
            return FloorCap;
        }

        var floors = (int)((long)FloorCap * count / total);
        return count > 0 && floors <= below ? Math.Min(below + 1, FloorCap - 1) : floors;
    }

    /// <summary>
    /// Solid, tentative and outline floors when an agent reported more tasks done than are merged (T043): the
    /// tentative part is scaled like the solid part above the cap.
    /// </summary>
    private static (int Solid, int Tentative, int Outline) Floors(int done, int tentativeDone, int remaining)
    {
        var total = done + remaining;
        if (total <= FloorCap)
        {
            return (done, tentativeDone - done, total - tentativeDone);
        }

        var solid = Scaled(done, total, 0);
        var end = Scaled(tentativeDone, total, solid);
        return (solid, end - solid, FloorCap - end);
    }

    private static (int Solid, int Tentative, int Outline) BuildingFloors(FeatureView f)
    {
        if (f.PlaceholderHeight)
        {
            return (0, 0, 0);
        }

        if (TentativeDone(f) is int t)
        {
            return Floors(Math.Max(0, f.TasksDone), t, Math.Max(0, f.TasksRemaining));
        }

        var (solid, outline) = Floors(f.TasksDone, f.TasksRemaining);
        return (solid, 0, outline);
    }

    /// <summary>The agent-reported done count when it is above the merged count, capped at the total; else null.</summary>
    private static int? TentativeDone(FeatureView f) =>
        f.TasksTentativeDone is int t && t > f.TasksDone && !f.PlaceholderHeight
            ? Math.Min(t, Math.Max(0, f.TasksDone) + Math.Max(0, f.TasksRemaining))
            : null;

    internal static IEnumerable<MapObject> Buildings(ColonyView view, HashSet<int> occupied, Sprites.ISpriteSet sprites)
    {
        var features = view.Features;
        var names = features.Select(BuildingName).ToList();
        var labels = Layout.UniqueLabels(names);
        for (var i = 0; i < features.Count; i++)
        {
            var building = Building(features[i], labels[i], i, occupied.Contains(i), Staleness.IsFeatureStale(view, features[i]));
            Sprites.SpriteDrawing.Apply(building, sprites, BuildingFloors(features[i]));
            yield return building;
        }
    }

    /// <summary>A building's label without shortening, as the hover tooltip shows it.</summary>
    internal static string FullLabel(FeatureView feature)
    {
        ArgumentNullException.ThrowIfNull(feature);
        return BuildingName(feature) + TaskCount(feature);
    }

    /// <summary>" · N tasks" with the true count, or nothing for a feature without tasks.</summary>
    private static string TaskCount(FeatureView f)
    {
        var total = f.TasksDone + f.TasksRemaining;
        var tasks = total == 1 ? "task" : "tasks";
        return f.PlaceholderHeight || total == 0 ? ""
            : TentativeDone(f) is int t ? $" · {f.TasksDone}/{total} {tasks} ({t})"
            : $" · {total} {tasks}";
    }

    private static string BuildingName(FeatureView f)
    {
        var number = f.Number is int n ? n.ToString("000", CultureInfo.InvariantCulture) : f.Id ?? "?";
        return f.Name is null ? number : $"{number} {f.Name}";
    }

    private static MapObject Building(FeatureView feature, string label, int index, bool agentInside, bool stale)
    {
        var id = "building:" + (feature.Id ?? index.ToString(CultureInfo.InvariantCulture));
        var o = new MapObject(id, "building", Layout.BuildingTile(index), Layout.BuildingSize);
        o.Body.Polygon("lot", Shapes.Diamond(o.Tile, Layout.BuildingSize, 0), Fill.Solid, Palette.Lot, Palette.LotEdge);
        var (solid, tentative, outline) = BuildingFloors(feature);
        var height = Height(feature);
        var stakes = StageDrawing.HasStakes(feature);
        if (stakes)
        {
            StageDrawing.Stakes(o, front: false);
        }

        BuildingBody(o, feature, (solid, tentative, outline), height, agentInside);
        if (stakes)
        {
            StageDrawing.Stakes(o, front: true);
        }

        var roofTop = Shapes.Diamond(o.Tile, Layout.BuildingSize, height)[0];
        var text = label + TaskCount(feature);
        o.Overlay.Label(text, roofTop.X, roofTop.Y - Shapes.LabelGap, Palette.LabelBorder, Palette.LabelText);
        ProgressBar(o.Overlay, feature.Progress, roofTop.X, roofTop.Y - Shapes.LabelGap + 4);
        if (stale)
        {
            o.StaleMark(height, new Point2(roofTop.X, roofTop.Y + 12), Body(o, height));
        }

        return o;
    }

    /// <summary>The body's diamond raised by <paramref name="lift"/>: the lot moved in by <see cref="Layout.BuildingInset"/> (012 FR-017).</summary>
    internal static Point2[] Body(MapObject o, int lift = 0) => Layout.BuildingBody(o.Tile, lift);

    /// <summary>The building's height in pixels: its floors, at least the placeholder floor; 0 for a flat blueprint.</summary>
    internal static int Height(FeatureView feature)
    {
        var (solid, tentative, outline) = BuildingFloors(feature);
        return StageDrawing.IsFlat(feature) ? 0 : Math.Max(solid + tentative + outline, PlaceholderFloors) * Layout.FloorHeight;
    }

    /// <summary>Where building <paramref name="index"/>'s label is drawn: its center X and its bottom Y.</summary>
    internal static Point2 LabelAnchor(FeatureView feature, int index)
    {
        var roofTop = Shapes.Diamond(Layout.BuildingTile(index), Layout.BuildingSize, Height(feature))[0];
        return roofTop with { Y = roofTop.Y - Shapes.LabelGap };
    }

    /// <summary>The building at its stage (012): flat blueprint, hologram box, or floors with tags or the finished look.</summary>
    private static void BuildingBody(MapObject o, FeatureView feature, (int Solid, int Tentative, int Outline) floors, int height, bool agentInside)
    {
        if (StageDrawing.IsFlat(feature))
        {
            StageDrawing.BlueprintOverlay(o);
            if (StageDrawing.IsCleared(feature))
            {
                StageDrawing.BlueprintGrid(o);
            }

            return;
        }

        if (floors.Solid + floors.Tentative + floors.Outline == 0)
        {
            StageDrawing.HologramBox(o, height);
            return;
        }

        DrawFloors(o, floors, agentInside);
        StageDrawing.TaskTags(o, feature);
        if (FinishDrawing.IsFinished(feature))
        {
            FinishDrawing.Draw(o, height);
        }
    }

    private static void DrawFloors(MapObject o, (int Solid, int Tentative, int Outline) floors, bool agentInside)
    {
        var (solid, tentative, outline) = floors;
        var solidColors = new BoxColors(Palette.BuildingTop, Palette.BuildingLeft, Palette.BuildingRight, Palette.Edge);
        var holoColors = new BoxColors(Palette.Hologram, Palette.Hologram, Palette.Hologram, Palette.Hologram);
        var solidHeight = solid * Layout.FloorHeight;
        var total = (solid + tentative + outline) * Layout.FloorHeight;
        var ground = Body(o);
        if (solid > 0)
        {
            o.Body.Walls("floor_solid", ground, 0, solidHeight, solidColors, Fill.Solid);
            if (tentative + outline > 0)
            {
                o.Body.Top("floor_solid", ground, solidHeight, solidColors, Fill.Solid);
            }
        }

        if (tentative > 0)
        {
            // Reported by an agent, not yet merged: a dashed outline with no fill, never color alone (SC-006).
            o.Body.Walls("floor_tentative", ground, solidHeight, tentative * Layout.FloorHeight, holoColors, Fill.Outline, dashed: true);
        }

        if (outline > 0)
        {
            o.Body.Walls("floor_outline", ground, solidHeight + (tentative * Layout.FloorHeight), outline * Layout.FloorHeight, holoColors, Fill.Outline);
        }

        for (var floor = 1; floor < solid + tentative + outline; floor++)
        {
            var at = Body(o, floor * Layout.FloorHeight);
            var color = floor < solid ? Palette.FloorLineSolid : Palette.FloorLineOutline;
            var tentativeFloor = floor > solid && floor <= solid + tentative;
            o.Body.Line("floor_line", at[3], at[2], color, dashed: tentativeFloor, faint: true);
            o.Body.Line("floor_line", at[2], at[1], color, dashed: tentativeFloor, faint: true);
        }

        var open = tentative + outline > 0;
        Roof(o, total, open ? holoColors : solidColors, open ? Fill.Outline : Fill.Solid, dashed: outline == 0 && tentative > 0, agentInside);
    }

    /// <summary>The roof, or with an agent inside the cutaway placeholder: an open, dashed roof line (FR-007).</summary>
    private static void Roof(MapObject o, int height, BoxColors colors, Fill fill, bool dashed, bool agentInside)
    {
        if (agentInside)
        {
            o.Body.Polygon("cutaway", Body(o, height), Fill.Outline, Palette.Cutaway, Palette.Cutaway, dashed: true);
            return;
        }

        o.Body.Top("roof", Body(o), height, colors, fill, dashed);
    }

    /// <summary>The progress bar draws the model's progress as given (FR-004), with the percent as text; a full bar is drawn only on hover (FR-028).</summary>
    private static void ProgressBar(Shapes s, double progress, int centerX, int top)
    {
        progress = double.IsNaN(progress) ? 0 : Math.Clamp(progress, 0, 1);
        if (progress >= 1)
        {
            s = s.HoverOnly;
        }

        var left = centerX - (ProgressBarWidth / 2);
        s.Polygon("progress_bar", Shapes.Rect(left - 1, top - 1, ProgressBarWidth + 2, 6), Fill.Solid, Palette.LabelBox, Palette.BarBorder);
        var width = (int)Math.Round(progress * ProgressBarWidth, MidpointRounding.AwayFromZero);
        if (width > 0)
        {
            var color = progress >= 1 ? Palette.Done : Palette.InProgress;
            s.Polygon("progress_fill", Shapes.Rect(left, top, width, 4), Fill.Solid, color, color);
        }

        var percent = (int)Math.Round(progress * 100, MidpointRounding.AwayFromZero);
        s.Text("progress_text", percent.ToString(CultureInfo.InvariantCulture) + "%", new Point2(left + ProgressBarWidth + 5, top - 2), 1, Palette.PercentText);
    }
}
