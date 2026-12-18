namespace MarsTown.Scene;

/// <summary>
/// Feature 8's farm: its draw list, in the unit square, projected flat onto the farm tiles, 4 wide and as deep as the
/// building rows (008 US5, <see cref="Layout.FarmDepth"/>).
/// </summary>
internal static class FarmDrawing
{
    internal const string Title = "Farm";

    /// <summary>Pixels from the farm's top corner down to its STALE mark (D5: the marks stay at the top).</summary>
    private const int TopMarkDrop = 12;

    internal static MapObject Field(FarmLayer farm, MapFrame frame, int buildings)
    {
        var depth = frame.FarmDepth(buildings);
        var o = new MapObject("farm", "farm", Layout.FarmTile, Layout.FarmWidth, sizeY: depth);
        Point2 At(UnitPoint p) => FarmPoint(p, depth);
        var top = At(new UnitPoint(0, 0));
        foreach (var mark in farm.Marks)
        {
            var points = mark.Points.Select(At).ToList();
            switch (mark.Kind)
            {
                case FarmMarkKind.Pane:
                    o.Body.Polygon("farm_pane", points, Fill.Solid, mark.Color, Palette.Edge);
                    break;
                case FarmMarkKind.Line when points.Count == 2:
                    o.Body.Line("farm_line", points[0], points[1], mark.Color);
                    break;
                case FarmMarkKind.Triangle:
                    o.Body.Polygon("farm_triangle", points, Fill.Solid, mark.Color, mark.Color);
                    break;
                case FarmMarkKind.Label when points.Count > 0 && mark.Text is { } text:
                    o.Body.Text("farm_text", text, points[0], 1, mark.Color);
                    break;
            }
        }

        if (farm.Stale)
        {
            o.StaleMark(0, top with { Y = top.Y + TopMarkDrop });
        }

        var title = farm.Label is null ? Title : $"{Title} · {farm.Label}";
        o.Overlay.Label(title, top.X, top.Y - Shapes.LabelGap + 6, Palette.LabelBorder, Palette.LabelText);
        return o;
    }

    /// <summary>A unit-square point on a farm <paramref name="depth"/> tiles deep: u over its width, v over its depth; whole pixels.</summary>
    private static Point2 FarmPoint(UnitPoint p, int depth)
    {
        var x = Layout.FarmTile.X + (p.U * Layout.FarmWidth);
        var y = Layout.FarmTile.Y + (p.V * depth);
        return new Point2(
            (int)Math.Round(Layout.OriginX + ((x - y) * Layout.TileWidth / 2), MidpointRounding.AwayFromZero),
            (int)Math.Round(Layout.OriginY + ((x + y) * Layout.TileHeight / 2), MidpointRounding.AwayFromZero));
    }
}
