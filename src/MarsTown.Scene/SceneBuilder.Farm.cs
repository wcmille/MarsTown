namespace MarsTown.Scene;

/// <summary>Feature 8's farm: its draw list, in the unit square, projected flat onto the farm tiles.</summary>
public static partial class SceneBuilder
{
    public const string FarmTitle = "Farm";

    private static MapObject FarmObject(FarmLayer farm)
    {
        var o = new MapObject("farm", "farm", Layout.FarmTile, Layout.FarmSize);
        foreach (var mark in farm.Marks)
        {
            var points = mark.Points.Select(FarmPoint).ToList();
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

        var title = farm.Label is null ? FarmTitle : $"{FarmTitle} · {farm.Label}";
        var top = FarmPoint(new UnitPoint(0, 0));
        o.Overlay.Label(title, top.X, top.Y - Shapes.LabelGap + 6, Palette.LabelBorder, Palette.LabelText);
        return o;
    }

    /// <summary>A unit-square point on the farm tiles, rounded to whole pixels.</summary>
    private static Point2 FarmPoint(UnitPoint p)
    {
        var x = Layout.FarmTile.X + (p.U * Layout.FarmSize);
        var y = Layout.FarmTile.Y + (p.V * Layout.FarmSize);
        return new Point2(
            (int)Math.Round(Layout.OriginX + ((x - y) * Layout.TileWidth / 2), MidpointRounding.AwayFromZero),
            (int)Math.Round(Layout.OriginY + ((x + y) * Layout.TileHeight / 2), MidpointRounding.AwayFromZero));
    }
}
