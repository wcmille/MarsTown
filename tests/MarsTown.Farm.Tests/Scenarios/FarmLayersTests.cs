using MarsTown.Farm.Days;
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

    [Fact]
    public void T044_a_stale_farm_layer_is_marked_stale_and_a_fresh_one_is_not()
    {
        // 008 T044, D5: the map shades the whole footprint of a stale farm.
        Assert.True(FarmLayers.From(Farm(FarmState.Stale)).Stale);
        Assert.False(FarmLayers.From(Farm()).Stale);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(10)]
    public void T044_an_empty_farm_is_one_gray_fallow_slab_over_the_whole_area_labeled_no_data_at_the_top(int depth)
    {
        // 008 T044, US5 sc.6, D5.
        var area = FarmNow.AreaFor(4, depth);
        var layer = FarmLayers.From(FarmDeriver.Derive(null, FarmState.Empty, area));

        var slab = Assert.Single(layer.Marks, m => m.Kind == FarmMarkKind.Pane);
        Assert.Equal([new UnitPoint(0, 0), new UnitPoint(1, 0), new UnitPoint(1, 1), new UnitPoint(0, 1)], slab.Points);
        Assert.True(slab.Color.R == slab.Color.G && slab.Color.G == slab.Color.B, $"{slab.Color} is not gray");
        var label = Assert.Single(layer.Marks, m => m.Kind == FarmMarkKind.Label);
        Assert.Equal(FarmDeriver.NoDataLabel, label.Text);
        Assert.Equal(new UnitPoint(4.0 / area.Width, 4.0 / area.Height), label.Points[0]);
        Assert.Equal(FarmDeriver.NoDataLabel, layer.Label);
    }
}
