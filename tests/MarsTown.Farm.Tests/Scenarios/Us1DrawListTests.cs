using MarsTown.Farm.Plots;

namespace MarsTown.Farm.Tests.Scenarios;

public sealed class Us1DrawListTests
{
    private static readonly PlotRect Area = new(0, 0, 800, 500);

    private static FarmView FourStates() => FarmDeriver.Derive(
        Us1PlotTests.Report([
            Us1PlotTests.File("src/Healthy.cs", 10, 90),
            Us1PlotTests.File("src/Struggling.cs", 10, 65),
            Us1PlotTests.File("src/Broken.cs", 10, 30),
            Us1PlotTests.File("src/Unmeasured.cs", 10, null),
        ]),
        FarmState.Fresh,
        Area);

    /// <summary>The items drawn for one plot: from its pane up to the next pane.</summary>
    private static List<DrawItem> ItemsOf(IReadOnlyList<DrawItem> list, Plot plot)
    {
        var start = list.ToList().FindIndex(i => i is DrawRect r && r.Rect == plot.Rect);
        Assert.True(start >= 0, $"no pane for {plot.Path}");
        return [.. list.Skip(start).TakeWhile((item, n) => n == 0 || item is not DrawRect)];
    }

    private static List<DrawItem> ItemsOf(string path)
    {
        var farm = FourStates();
        return ItemsOf(FarmDrawList.From(farm), farm.Plots.Single(p => p.Path == path));
    }

    private static bool Vertical(DrawLine l) => l.X1 == l.X2 && l.Y1 != l.Y2;

    private static bool Diagonal(DrawLine l) => l.X1 != l.X2 && l.Y1 != l.Y2;

    [Fact]
    public void A_healthy_plot_has_crop_rows_of_upright_stems_and_leaves()
    {
        var items = ItemsOf("src/Healthy.cs");

        Assert.Equal(FarmDrawList.Crops, Assert.IsType<DrawRect>(items[0]).Pattern);
        var lines = items.OfType<DrawLine>().ToList();
        Assert.NotEmpty(lines);
        Assert.All(lines, l => Assert.True(Vertical(l)));
        Assert.NotEmpty(items.OfType<DrawTriangle>());
    }

    [Fact]
    public void A_struggling_plot_has_sparser_crops_than_a_healthy_one()
    {
        var healthy = ItemsOf("src/Healthy.cs").OfType<DrawLine>().Count();
        var items = ItemsOf("src/Struggling.cs");

        Assert.Equal(FarmDrawList.SparseCrops, Assert.IsType<DrawRect>(items[0]).Pattern);
        var stems = items.OfType<DrawLine>().ToList();
        Assert.NotEmpty(stems);
        Assert.All(stems, l => Assert.True(Vertical(l)));
        Assert.True(stems.Count * 2 <= healthy, $"{stems.Count} stems against {healthy}");
    }

    [Fact]
    public void A_broken_plot_has_weeds_and_diagonal_cracks_and_no_stems()
    {
        var items = ItemsOf("src/Broken.cs");

        Assert.Equal(FarmDrawList.WeedsCracks, Assert.IsType<DrawRect>(items[0]).Pattern);
        var lines = items.OfType<DrawLine>().ToList();
        Assert.NotEmpty(lines);
        Assert.All(lines, l => Assert.True(Diagonal(l)));
        Assert.NotEmpty(items.OfType<DrawTriangle>());
    }

    [Fact]
    public void A_not_measured_plot_is_fallow_with_a_label_and_no_crops()
    {
        var items = ItemsOf("src/Unmeasured.cs");

        Assert.Equal(FarmDrawList.Fallow, Assert.IsType<DrawRect>(items[0]).Pattern);
        Assert.Empty(items.OfType<DrawTriangle>());
        Assert.Contains(items.OfType<DrawLabel>(), l => l.Text == FarmDrawList.NotMeasuredLabel);
    }

    /// <summary>What a plot looks like with every color the same and no text (008 FR-025: text is hover-only).</summary>
    private static List<DrawItem> Shape(IEnumerable<DrawItem> items)
    {
        var one = new DrawColor(128, 128, 128);
        return [.. items.Where(i => i is not DrawLabel).Select(i => i switch
        {
            DrawRect r => r with { Fill = one, Pattern = "" },
            DrawLine l => l with { Color = one },
            DrawTriangle t => t with { Fill = one },
            _ => i,
        })];
    }

    [Fact]
    public void T053_a_not_measured_plot_is_hatched_with_parallel_diagonal_lines()
    {
        // 008 FR-025: a fallow texture, unlike crops (upright stems), weeds (triangles) and cracks (a zigzag).
        var lines = ItemsOf("src/Unmeasured.cs").OfType<DrawLine>().ToList();

        Assert.True(lines.Count >= 3, $"{lines.Count} hatch lines");
        Assert.All(lines, l => Assert.True(Diagonal(l)));
        Assert.Single(lines.Select(l => Math.Round((l.Y2 - l.Y1) / (l.X2 - l.X1), 6)).Distinct());
    }

    [Fact]
    public void T053_with_all_colors_equal_and_no_text_a_not_measured_plot_differs_from_every_other_state_and_from_an_empty_slab()
    {
        var farm = FourStates();
        var list = FarmDrawList.From(farm);
        var at = farm.Plots.Single(p => p.Path == "src/Unmeasured.cs").Rect;
        var shapes = farm.Plots.ToDictionary(p => p.State, p => Shape(ItemsOf(list, p)).Select(i => Moved(i, p.Rect, at)).ToList());
        var slab = Shape([new DrawRect(at, new DrawColor(120, 120, 120), FarmDrawList.Fallow)]);

        var fallow = shapes[PlotState.NotMeasured];
        Assert.NotEqual(slab, fallow);
        Assert.All(shapes.Where(s => s.Key != PlotState.NotMeasured), s => Assert.NotEqual(s.Value, fallow));
    }

    /// <summary>The item moved from plot <paramref name="from"/> to plot <paramref name="to"/> (all four plots are the same size).</summary>
    private static DrawItem Moved(DrawItem item, PlotRect from, PlotRect to)
    {
        var (dx, dy) = (to.X - from.X, to.Y - from.Y);
        return item switch
        {
            DrawRect r => r with { Rect = r.Rect with { X = r.Rect.X + dx, Y = r.Rect.Y + dy } },
            DrawLine l => l with { X1 = l.X1 + dx, Y1 = l.Y1 + dy, X2 = l.X2 + dx, Y2 = l.Y2 + dy },
            DrawTriangle t => t with { X1 = t.X1 + dx, Y1 = t.Y1 + dy, X2 = t.X2 + dx, Y2 = t.Y2 + dy, X3 = t.X3 + dx, Y3 = t.Y3 + dy },
            _ => item,
        };
    }

    [Fact]
    public void The_not_measured_label_sits_at_the_far_corner_of_the_plot_away_from_the_file_label()
    {
        var farm = FourStates();
        var plot = farm.Plots.Single(p => p.Path == "src/Unmeasured.cs");
        var labels = ItemsOf(FarmDrawList.From(farm), plot).OfType<DrawLabel>().ToList();

        var name = Assert.Single(labels, l => l.Text == plot.Label);
        var note = Assert.Single(labels, l => l.Text == FarmDrawList.NotMeasuredLabel);
        Assert.True(note.Y >= plot.Rect.Y + (plot.Rect.Height / 2), $"note at {note.Y}, plot {plot.Rect.Y} to {plot.Rect.Y + plot.Rect.Height}");
        Assert.True(note.Y < plot.Rect.Y + plot.Rect.Height, "the note stays inside the plot");
        Assert.True(note.Y - name.Y >= 14, "the note is at least a label height below the name");
        Assert.True(note.X >= plot.Rect.X + (plot.Rect.Width / 2), $"note x {note.X} is not at the plot's far corner (plot {plot.Rect.X} to {plot.Rect.X + plot.Rect.Width})");
    }

    [Fact]
    public void Every_plot_is_labeled_and_its_shapes_stay_inside_it()
    {
        var farm = FourStates();
        var list = FarmDrawList.From(farm);

        foreach (var plot in farm.Plots)
        {
            var items = ItemsOf(list, plot);
            Assert.Contains(items.OfType<DrawLabel>(), l => l.Text == plot.Label);
            var r = plot.Rect;
            bool Inside(double x, double y) => x >= r.X - 1e-9 && x <= r.X + r.Width + 1e-9 && y >= r.Y - 1e-9 && y <= r.Y + r.Height + 1e-9;
            Assert.All(items.OfType<DrawLine>(), l => Assert.True(Inside(l.X1, l.Y1) && Inside(l.X2, l.Y2), plot.Path));
            Assert.All(items.OfType<DrawTriangle>(), t => Assert.True(Inside(t.X1, t.Y1) && Inside(t.X2, t.Y2) && Inside(t.X3, t.Y3), plot.Path));
        }
    }

    [Fact]
    public void Healthy_and_broken_differ_in_grayscale_by_shape_not_only_by_shade()
    {
        static string Shape(List<DrawItem> items) =>
            $"vertical {items.OfType<DrawLine>().Count(Vertical)}, diagonal {items.OfType<DrawLine>().Count(Diagonal)}";

        var healthy = ItemsOf("src/Healthy.cs");
        var broken = ItemsOf("src/Broken.cs");

        Assert.NotEqual(Shape(healthy), Shape(broken));
        Assert.Equal(0, broken.OfType<DrawLine>().Count(Vertical));
        Assert.Equal(0, healthy.OfType<DrawLine>().Count(Diagonal));

        // Even where the gray of the panes is close, the line shades stand out from their own pane.
        foreach (var items in new[] { healthy, broken })
        {
            var pane = ((DrawRect)items[0]).Fill.Gray;
            Assert.All(items.OfType<DrawLine>(), l => Assert.True(Math.Abs(l.Color.Gray - pane) >= 40, $"line gray {l.Color.Gray} on pane {pane}"));
        }
    }

    [Fact]
    public void An_empty_or_stale_farm_draws_its_label()
    {
        var empty = FarmDeriver.Derive(null, FarmState.Empty, Area);
        var stale = FourStates() with { State = FarmState.Stale, Label = FarmDeriver.StaleLabel };

        Assert.Equal([new DrawLabel(Area.X, Area.Y, FarmDeriver.NoDataLabel)], FarmDrawList.From(empty));
        Assert.Contains(new DrawLabel(Area.X, Area.Y, FarmDeriver.StaleLabel), FarmDrawList.From(stale));
    }

    [Fact]
    public void The_same_farm_gives_the_same_list()
    {
        var first = FarmDrawList.From(FourStates());

        Assert.NotEmpty(first);
        Assert.Equal(first, FarmDrawList.From(FourStates()));
    }
}
