namespace MarsTown.Scene;

/// <summary>
/// Feature 8's farm: its draw list, in the unit square, projected flat onto the farm tiles, as wide as the building line
/// and as deep as the building rows (008 US5, FR-022). Each plot is a hover target of its own, and all farm text is shown
/// only on hover, as the standard label (FR-024).
/// </summary>
internal static class FarmDrawing
{
    internal const string Title = "Farm";

    /// <summary>The object id prefix of a plot; the rest is the plot's report path.</summary>
    internal const string PlotPrefix = "farm-plot:";

    private const string Separator = " · ";

    /// <summary>Pixels from the farm's top corner down to its STALE mark (D5: the marks stay at the top).</summary>
    private const int TopMarkDrop = 12;

    /// <summary>Pixels from an object's top corner up to the bottom of its hover label.</summary>
    private const int LabelRise = Shapes.LabelGap - 6;

    internal static MapObject Field(FarmLayer farm, MapFrame frame, int buildings)
    {
        var (tile, width, depth) = (frame.FarmTile, frame.FarmWidth, frame.FarmDepth(buildings));
        var o = new MapObject(frame, "farm", "farm", tile, width, sizeY: depth);
        Point2 At(UnitPoint p) => frame.Project(tile.X + (p.U * width), tile.Y + (p.V * depth));
        var texts = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var tops = new Dictionary<string, Point2>(StringComparer.Ordinal);
        var titles = new List<string> { Title };
        if (farm.Label is { } state)
        {
            titles.Add(state);
        }

        foreach (var mark in farm.Marks)
        {
            var points = mark.Points.Select(At).ToList();
            var shapes = mark.Plot is { } plot ? o.Body.Part(PlotPrefix + plot) : o.Body;
            switch (mark.Kind)
            {
                case FarmMarkKind.Pane:
                    shapes.Polygon("farm_pane", points, Fill.Solid, mark.Color, Palette.Edge);
                    if (mark.Plot is { } paned && points.Count > 0)
                    {
                        tops.TryAdd(paned, MapFrame.Apex(points));
                    }

                    break;
                case FarmMarkKind.Line when points.Count == 2:
                    shapes.Line("farm_line", points[0], points[1], mark.Color);
                    break;
                case FarmMarkKind.Triangle:
                    shapes.Polygon("farm_triangle", points, Fill.Solid, mark.Color, mark.Color);
                    break;
                case FarmMarkKind.Label when points.Count > 0 && mark.Text is { } text:
                    if (mark.Plot is { } labeled)
                    {
                        texts.TryAdd(labeled, []);
                        texts[labeled].Add(text);
                        tops.TryAdd(labeled, points[0]);
                    }
                    else
                    {
                        titles.Add(text);
                    }

                    break;
            }
        }

        foreach (var (plot, lines) in texts)
        {
            var at = tops[plot];
            o.Body.Part(PlotPrefix + plot).Label(string.Join(Separator, lines), at.X, at.Y - LabelRise, Palette.LabelBorder, Palette.LabelText);
        }

        var top = MapFrame.Apex(o.Ground);
        if (farm.Stale)
        {
            o.StaleMark(0, top with { Y = top.Y + TopMarkDrop });
        }

        o.Overlay.Label(string.Join(Separator, titles.Distinct(StringComparer.Ordinal)), top.X, top.Y - LabelRise, Palette.LabelBorder, Palette.LabelText);
        return o;
    }
}
