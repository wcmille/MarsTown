using MarsTown.Farm.Plots;
using MarsTown.Scene;

namespace MarsTown.Farm.Tests.Scenarios;

public sealed class FarmLayersTests
{
    private static readonly PlotRect Area = new(100, 50, 400, 400);

    private static FarmView Farm(FarmState state = FarmState.Fresh) => FarmDeriver.Derive(
        Us1PlotTests.Report([Us1PlotTests.File("src/A.cs", 30, 90), Us1PlotTests.File("src/B.cs", 10, 30)]),
        state,
        Area);

    [Fact]
    public void Every_draw_item_becomes_a_mark_in_the_unit_square()
    {
        var farm = Farm();
        var items = FarmDrawList.From(farm);

        var layer = FarmLayers.From(farm);

        Assert.Equal(items.Count, layer.Marks.Count);
        Assert.All(layer.Marks.SelectMany(m => m.Points), p => Assert.True(p.U is >= 0 and <= 1 && p.V is >= 0 and <= 1, $"{p}"));
        Assert.Equal(
            items.Select(i => i.GetType().Name.Replace("Draw", string.Empty, StringComparison.Ordinal)),
            layer.Marks.Select(m => m.Kind == FarmMarkKind.Pane ? "Rect" : m.Kind.ToString()));
    }

    [Fact]
    public void Panes_tile_the_unit_square_and_keep_their_colors()
    {
        var farm = Farm();
        var panes = layerPanes(FarmLayers.From(farm));

        Assert.Equal(2, panes.Count);
        Assert.Equal(1.0, panes.Sum(p => (p.Points[1].U - p.Points[0].U) * (p.Points[2].V - p.Points[1].V)), 6);
        var rect = FarmDrawList.From(farm).OfType<DrawRect>().First();
        Assert.Equal(new Rgba(rect.Fill.R, rect.Fill.G, rect.Fill.B), panes[0].Color);
        Assert.Equal(new UnitPoint((rect.Rect.X - Area.X) / Area.Width, (rect.Rect.Y - Area.Y) / Area.Height), panes[0].Points[0]);

        static List<FarmMark> layerPanes(FarmLayer layer) => [.. layer.Marks.Where(m => m.Kind == FarmMarkKind.Pane)];
    }

    [Fact]
    public void Labels_keep_their_text_and_the_farm_label_is_the_layer_label()
    {
        var layer = FarmLayers.From(Farm(FarmState.Stale));

        Assert.Equal("stale", layer.Label);
        Assert.Contains(layer.Marks, m => m.Kind == FarmMarkKind.Label && m.Text == "A.cs");
        Assert.DoesNotContain(layer.Marks, m => m.Text == "stale");
    }
}
