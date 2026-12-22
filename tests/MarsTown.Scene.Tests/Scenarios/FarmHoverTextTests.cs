using MarsTown.Scene.Menu;
using MarsTown.Scene.Sprites;

namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// Spec 008 T051 (FR-024, SC-007): the farm's white text (plot names, "not measured", "no data") shows only on hover, for
/// the plot under the pointer, as the standard hover label (004 FR-020); the STALE mark stays.
/// </summary>
public class FarmHoverTextTests
{
    private static readonly Rgba Green = new(46, 125, 50);
    private static readonly Rgba Gray = new(120, 120, 120);
    private static readonly Rgba White = new(255, 255, 255);

    /// <summary>Two plots side by side along u: A.cs healthy, B.cs not measured.</summary>
    private static FarmLayer Farm(string? label = null) => new(label, [
        new FarmMark(FarmMarkKind.Pane, [new(0, 0), new(0.5, 0), new(0.5, 1), new(0, 1)], Green) { Plot = "src/A.cs" },
        new FarmMark(FarmMarkKind.Label, [new(0.02, 0.02)], White, "A.cs") { Plot = "src/A.cs" },
        new FarmMark(FarmMarkKind.Line, [new(0.25, 0.5), new(0.25, 0.4)], White) { Plot = "src/A.cs" },
        new FarmMark(FarmMarkKind.Pane, [new(0.5, 0), new(1, 0), new(1, 1), new(0.5, 1)], Gray) { Plot = "src/B.cs" },
        new FarmMark(FarmMarkKind.Label, [new(0.52, 0.02)], White, "B.cs") { Plot = "src/B.cs" },
        new FarmMark(FarmMarkKind.Label, [new(0.98, 0.98)], White, "not measured") { Plot = "src/B.cs" },
    ]);

    /// <summary>An empty farm: one fallow slab over the whole area, the farm's own, labeled "no data".</summary>
    private static FarmLayer Empty() => new("no data", [new FarmMark(FarmMarkKind.Pane, [new(0, 0), new(1, 0), new(1, 1), new(0, 1)], Gray)]);

    private static Scene Build(FarmLayer farm, int view = 0) => SceneBuilder.Build(
        ColonyReader.Read(Fixture.Text("three-specs.json")), [], farm, EmptySpriteSet.Instance, SceneSize.Default, new SceneOptions { View = view });

    private static bool IsFarm(Primitive p) => p.Kind == "farm";

    private static List<string> FarmTexts(Scene scene) => [.. scene.Primitives.OfType<TextPrimitive>().Where(IsFarm).Select(t => t.Text)];

    [Fact]
    public void With_no_hover_the_farm_draws_no_white_text()
    {
        Assert.Empty(FarmTexts(Build(Farm())));
        Assert.Empty(FarmTexts(Build(Empty())));
        Assert.DoesNotContain(Build(Farm()).Primitives.OfType<TextPrimitive>(), t => IsFarm(t) && t.Color == White);
    }

    [Fact]
    public void A_stale_farm_keeps_its_STALE_mark_at_rest_and_nothing_else()
    {
        Assert.Equal(["STALE"], FarmTexts(Build(Farm("stale") with { Stale = true })));
    }

    /// <summary>The middle of the farm pane of <paramref name="plot"/>.</summary>
    private static Point2 Middle(Scene scene, string plot)
    {
        var pane = scene.Primitives.OfType<PolygonPrimitive>().Single(p => p.Part == "farm_pane" && p.ObjectId == "farm-plot:" + plot);
        return new Point2((int)pane.Points.Average(q => q.X), (int)pane.Points.Average(q => q.Y));
    }

    public static TheoryData<int> Views => [.. Enumerable.Range(0, 8)];

    [Theory]
    [MemberData(nameof(Views))]
    public void Hovering_a_plot_shows_only_that_plots_text_as_the_standard_label(int view)
    {
        var scene = Build(Farm(), view);

        foreach (var (plot, text) in new[] { ("src/A.cs", "A.cs"), ("src/B.cs", "B.cs · not measured") })
        {
            var id = Hover.ObjectAt(scene, Middle(scene, plot));
            Assert.Equal("farm-plot:" + plot, id);
            var added = scene.WithHover(id).Primitives.Skip(scene.Primitives.Count).ToList();
            var label = Assert.IsType<TextPrimitive>(Assert.Single(added, p => p.Part == "label"));
            Assert.Equal(text, label.Text);
            Assert.Equal(Palette.LabelText, label.Color);
            var box = Assert.IsType<PolygonPrimitive>(Assert.Single(added, p => p.Part == "label_box"));
            Assert.Equal(Palette.LabelBox, box.Color);
            Assert.Equal(2, added.Count);
        }
    }

    [Fact]
    public void Hovering_a_plot_of_a_stale_farm_shows_that_plots_text()
    {
        var scene = Build(Farm("stale") with { Stale = true });

        Assert.Equal("farm-plot:src/A.cs", Hover.ObjectAt(scene, Middle(scene, "src/A.cs")));
    }

    [Fact]
    public void Not_measured_shows_only_on_hover_of_its_plot()
    {
        var scene = Build(Farm());

        Assert.DoesNotContain(FarmTexts(scene.WithHover("farm-plot:src/A.cs")), t => t.Contains("not measured", StringComparison.Ordinal));
        Assert.Contains("B.cs · not measured", FarmTexts(scene.WithHover("farm-plot:src/B.cs")));
    }

    [Fact]
    public void No_data_shows_only_on_hover_of_the_empty_farm_in_its_title()
    {
        var scene = Build(Empty());
        var slab = scene.Primitives.OfType<PolygonPrimitive>().Single(p => p.Part == "farm_pane");
        var middle = new Point2((int)slab.Points.Average(q => q.X), (int)slab.Points.Average(q => q.Y));

        Assert.Equal("farm", Hover.ObjectAt(scene, middle));
        Assert.Equal(["Farm · no data"], FarmTexts(scene.WithHover("farm")));
    }

    [Fact]
    public void The_plot_label_sits_above_its_plots_top_corner()
    {
        var scene = Build(Farm());
        var pane = scene.Primitives.OfType<PolygonPrimitive>().Single(p => p.Part == "farm_pane" && p.ObjectId == "farm-plot:src/A.cs");
        var y = pane.Points.Min(p => p.Y);
        var top = pane.Points.First(p => p.Y == y);

        var box = (PolygonPrimitive)scene.WithHover("farm-plot:src/A.cs").Primitives.Last(p => p.Part == "label_box");
        Assert.InRange((box.Points.Min(p => p.X) + box.Points.Max(p => p.X)) / 2, top.X - 1, top.X + 1);
        Assert.True(box.Points.Max(p => p.Y) <= top.Y, $"label bottom {box.Points.Max(p => p.Y)} is below the plot's top {top.Y}");
    }
}
