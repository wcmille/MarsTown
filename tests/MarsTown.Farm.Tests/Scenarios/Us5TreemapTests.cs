using MarsTown.Farm.Days;
using MarsTown.Farm.Plots;
using MarsTown.Farm.Report;
using MarsTown.Scene;

namespace MarsTown.Farm.Tests.Scenarios;

/// <summary>
/// 008 T041 (US5, FR-020, FR-002, D3): the treemap fills an area of the farm's shape, 4 tiles wide and as deep as the
/// building rows, with plots about square on the ground.
/// </summary>
public sealed class Us5TreemapTests
{
    private static readonly int[] Weights = [60, 45, 40, 30, 25, 20, 18, 15, 12, 10, 8, 6];

    private static CodeReport Twelve() =>
        Us1PlotTests.Report(Weights.Select((w, i) => Us1PlotTests.File($"src/F{i:00}.cs", w, 90)));

    /// <summary>40 files, a few under 1 percent of the total, and two not measured.</summary>
    private static CodeReport Forty() => Us1PlotTests.Report(
        Enumerable.Range(0, 40).Select(i => Us1PlotTests.File($"src/G{i:00}.cs", i < 36 ? 20 + i : 2, i % 3 == 0 ? 30 : 90)),
        [new NotMeasuredFile("src/N1.cs", 5, 90, "GPU"), new NotMeasuredFile("src/N2.cs", null, 90, "GPU")]);

    private static FarmView Derive(CodeReport report, int depth) =>
        FarmDeriver.Derive(report, FarmState.Fresh, FarmNow.AreaFor(4, depth));

    [Theory]
    [InlineData(4)]
    [InlineData(7)]
    [InlineData(13)]
    public void The_area_has_the_farms_shape_in_tile_units(int depth)
    {
        Assert.Equal(new PlotRect(0, 0, 4 * FarmNow.UnitsPerTile, depth * FarmNow.UnitsPerTile), FarmNow.AreaFor(4, depth));
    }

    [Theory]
    [InlineData(4)]
    [InlineData(7)]
    [InlineData(13)]
    public void Each_plots_share_of_the_area_is_its_share_of_the_complexity_within_one_percent(int depth)
    {
        var farm = Derive(Twelve(), depth);
        var total = Weights.Sum();

        Assert.Equal(depth / 4.0, farm.Area.Height / farm.Area.Width, 6);
        Assert.Equal(12, farm.Plots.Count);
        Assert.All(farm.Plots, p => Assert.Equal(p.Weight / total, p.Rect.Area / farm.Area.Area, 0.01 * p.Weight / total));
    }

    [Theory]
    [InlineData(4)]
    [InlineData(7)]
    [InlineData(13)]
    public void Every_plot_lies_inside_the_area_and_none_overlap(int depth)
    {
        var farm = Derive(Twelve(), depth);
        var a = farm.Area;
        const double eps = 1e-6;

        Assert.All(farm.Plots, p => Assert.True(
            p.Rect.X >= a.X - eps && p.Rect.Y >= a.Y - eps && p.Rect.X + p.Rect.Width <= a.X + a.Width + eps && p.Rect.Y + p.Rect.Height <= a.Y + a.Height + eps,
            $"{p.Path} {p.Rect} outside {a}"));
        for (var i = 0; i < farm.Plots.Count; i++)
        {
            for (var j = i + 1; j < farm.Plots.Count; j++)
            {
                var (r, s) = (farm.Plots[i].Rect, farm.Plots[j].Rect);
                var w = Math.Min(r.X + r.Width, s.X + s.Width) - Math.Max(r.X, s.X);
                var h = Math.Min(r.Y + r.Height, s.Y + s.Height) - Math.Max(r.Y, s.Y);
                Assert.False(w > eps && h > eps, $"{farm.Plots[i].Path} overlaps {farm.Plots[j].Path}");
            }
        }
    }

    [Theory]
    [InlineData(4)]
    [InlineData(7)]
    [InlineData(13)]
    public void Plots_are_about_square_on_the_ground(int depth)
    {
        // One area unit is the same length along tx and ty, so the rectangle's aspect is the aspect on the ground.
        var farm = Derive(Twelve(), depth);

        var mean = farm.Plots.Average(p => Math.Max(p.Rect.Width / p.Rect.Height, p.Rect.Height / p.Rect.Width));

        Assert.True(mean < 3, $"mean aspect {mean:F2} at depth {depth}");
    }

    [Fact]
    public void The_same_input_gives_the_same_plots_twice()
    {
        Assert.Equal(Derive(Twelve(), 13).Plots, Derive(Twelve(), 13).Plots);
    }

    [Fact]
    public void A_deeper_farm_has_the_same_plots_only_larger()
    {
        // FR-020: the 1 percent grouping and the report's 40-file limit do not depend on the depth.
        static List<(string, double, PlotState, string)> Plots(int depth) =>
            [.. Derive(Forty(), depth).Plots.Select(p => (p.Path, p.Weight, p.State, string.Join(",", p.Members)))];

        Assert.Contains(Derive(Forty(), 4).Plots, p => p.Members.Count > 0);
        Assert.Equal(Plots(4), Plots(7));
        Assert.Equal(Plots(4), Plots(13));
    }

    [Theory]
    [InlineData(4)]
    [InlineData(7)]
    [InlineData(13)]
    public void A_plots_label_inset_is_as_long_along_ty_as_along_tx_on_the_map(int depth)
    {
        // The map draws unit u over 4 tiles and unit v over the depth (FarmDrawing.FarmPoint), so a plot is not stretched.
        var marks = FarmLayers.From(Derive(Twelve(), depth)).Marks.ToList();
        var at = marks.FindIndex(m => m.Kind == FarmMarkKind.Pane);
        var (pane, label) = (marks[at], marks[at + 1]);

        Assert.Equal(FarmMarkKind.Label, label.Kind);
        Assert.Equal((label.Points[0].U - pane.Points[0].U) * 4, (label.Points[0].V - pane.Points[0].V) * depth, 9);
        Assert.True(label.Points[0].U > pane.Points[0].U, "the label is inset");
    }
}
