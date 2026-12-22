using MarsTown.Farm.Days;
using MarsTown.Farm.Plots;
using MarsTown.Farm.Report;
using MarsTown.Scene;

namespace MarsTown.Game.Tests;

public sealed class FarmLayersTests
{
    private static readonly PlotRect Area = new(100, 50, 400, 400);

    private static FarmView Farm(FarmState state = FarmState.Fresh) => FarmDeriver.Derive(
        new CodeReport(new DateTime(2026, 12, 16, 9, 10, 0), "abc1234", false, [File("src/A.cs", 30, 90), File("src/B.cs", 10, 30)], []),
        state,
        Area);

    private static ReportFile File(string path, int? cx, double? line) => new(path, 100, cx, line, 70, 60);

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
        // 008 FR-024 (changed on purpose, T051): "no data" is no mark of its own; the map shows it on hover in the farm's title.
        Assert.DoesNotContain(layer.Marks, m => m.Kind == FarmMarkKind.Label);
        Assert.Equal(FarmDeriver.NoDataLabel, layer.Label);
        Assert.Null(slab.Plot);
    }

    [Fact]
    public void T051_every_mark_of_a_plot_carries_the_plots_path()
    {
        // 008 FR-024: the map makes each plot a hover target of its own, with its own text.
        var farm = Farm();
        var layer = FarmLayers.From(farm);

        Assert.All(layer.Marks, m => Assert.Contains(m.Plot, farm.Plots.Select(p => p.Path)));
        foreach (var plot in farm.Plots)
        {
            var marks = layer.Marks.Where(m => m.Plot == plot.Path).ToList();
            Assert.Single(marks, m => m.Kind == FarmMarkKind.Pane);
            Assert.Contains(marks, m => m.Kind == FarmMarkKind.Label && m.Text == plot.Label);
        }
    }

    [Fact]
    public void A_grouped_plot_lists_its_member_files_for_the_map_017()
    {
        var area = new PlotRect(0, 0, 100, 100);
        var farm = new FarmView(
            FarmState.Fresh,
            null,
            null,
            [
                new Plot("src/A.cs", "A.cs", 1, PlotState.Healthy, new PlotRect(0, 0, 50, 100), []),
                new Plot("group:1", "3 small files", 1, PlotState.Healthy, new PlotRect(50, 0, 50, 100), ["src/x.cs", "src/y.cs"]),
            ],
            [])
        { Area = area };

        var layer = FarmLayers.From(farm);

        Assert.Equal([new FarmPlotMember("group:1", "src/x.cs"), new FarmPlotMember("group:1", "src/y.cs")], layer.Members);
    }
}
