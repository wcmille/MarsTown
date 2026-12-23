using MarsTown.Farm.Plots;
using MarsTown.Scene;

namespace MarsTown.Game;

/// <summary>
/// The farm's draw list for the map (004's <see cref="FarmLayer"/>): every point scaled into the unit square of the
/// farm area; the farm's own label (stale, no data) becomes the layer's label. It lives in the game, which joins the
/// farm and the scene, so the farm does not reference the scene.
/// </summary>
public static class FarmLayers
{
    private static readonly Rgba LabelColor = new(255, 255, 255);

    public static FarmLayer From(FarmView farm)
    {
        var area = farm.Area;
        UnitPoint P(double x, double y) =>
            new(area.Width > 0 ? (x - area.X) / area.Width : 0, area.Height > 0 ? (y - area.Y) / area.Height : 0);

        if (farm.State == FarmState.Empty)
        {
            // 008 D5: an empty farm is one fallow slab over the whole area; its "no data" is the layer's label, which the map
            // shows on hover in the farm's title (FR-024).
            return new FarmLayer(farm.Label, [Mark(FarmDrawList.FallowSlab(area))]);
        }

        // 008 FR-024: every mark carries its plot, so the map makes each plot a hover target with its own text; the files
        // of the grouped plots are listed so an anonymous agent's file finds its group's plot (017).
        var marks = farm.Plots.SelectMany(plot => FarmDrawList.ForPlot(plot).Select(item => Mark(item) with { Plot = plot.Path }));
        return new FarmLayer(farm.Label, [.. marks])
        {
            Stale = farm.State == FarmState.Stale,
            Members = [.. farm.Plots.SelectMany(plot => plot.Members.Select(file => new FarmPlotMember(plot.Path, file)))],
        };

        FarmMark Mark(DrawItem item) => item switch
        {
            DrawRect r => new FarmMark(
                FarmMarkKind.Pane,
                [P(r.Rect.X, r.Rect.Y), P(r.Rect.X + r.Rect.Width, r.Rect.Y), P(r.Rect.X + r.Rect.Width, r.Rect.Y + r.Rect.Height), P(r.Rect.X, r.Rect.Y + r.Rect.Height)],
                Color(r.Fill)),
            DrawLine l => new FarmMark(FarmMarkKind.Line, [P(l.X1, l.Y1), P(l.X2, l.Y2)], Color(l.Color)),
            DrawTriangle t => new FarmMark(FarmMarkKind.Triangle, [P(t.X1, t.Y1), P(t.X2, t.Y2), P(t.X3, t.Y3)], Color(t.Fill)),
            DrawLabel l => new FarmMark(FarmMarkKind.Label, [P(l.X, l.Y)], LabelColor, l.Text),
            _ => throw new InvalidOperationException($"unknown draw item {item.GetType().Name}"),
        };
    }

    private static Rgba Color(DrawColor c) => new(c.R, c.G, c.B);
}
