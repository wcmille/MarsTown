namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>Task T071, US11: the scene at any window size; the world is the same, the screen-anchored parts follow the edges (FR-025 to FR-027).</summary>
public sealed class Us11ResizeTests
{
    private static readonly string[] ScreenKinds = ["background", "banner", "ticker"];

    private static readonly TickerLine[] Lines =
    [
        new("Hodor", "t1", "built a floor", false),
        new("Floyd", "t2", "found a bug in " + string.Concat(Enumerable.Repeat("a very long ticker line ", 30)), false),
    ];

    private static Scene Build(int width, int height, ColonyView? view = null) =>
        SceneBuilder.Build(view ?? ColonyReader.Read(Fixture.Text("three-specs.json")), Lines, new SceneSize(width, height));

    [Theory]
    [InlineData(800, 600)]
    [InlineData(1920, 1080)]
    [InlineData(3440, 1440)]
    [InlineData(1080, 1920)]
    public void Us11_sc1_sc4_the_scene_has_the_window_size_and_the_ticker_strip_fills_the_bottom(int width, int height)
    {
        var scene = Build(width, height);

        Assert.Equal((width, height), (scene.Width, scene.Height));
        var strip = scene.Primitives.OfType<PolygonPrimitive>().Single(p => p.Part == "ticker_strip");
        Assert.Equal(new Bounds(0, height - SceneBuilder.TickerStripHeight, width, height), new Bounds(strip.Points.Min(p => p.X), strip.Points.Min(p => p.Y), strip.Points.Max(p => p.X), strip.Points.Max(p => p.Y)));
        Assert.Equal(new Bounds(0, 0, width, height - SceneBuilder.TickerStripHeight), scene.MapArea);
        var background = scene.Primitives.OfType<PolygonPrimitive>().Single(p => p.Kind == "background");
        Assert.Equal((width, height), (background.Points.Max(p => p.X), background.Points.Max(p => p.Y)));
    }

    [Theory]
    [InlineData(800, 600)]
    [InlineData(1080, 1920)]
    [InlineData(3440, 1440)]
    public void Us11_sc4_every_ticker_line_stays_inside_the_width_and_a_long_one_ends_in_an_ellipsis(int width, int height)
    {
        var texts = Build(width, height).Primitives.OfType<TextPrimitive>().Where(t => t.Kind == "ticker").ToList();

        Assert.All(texts, t => Assert.True(t.Position.X + BitmapFont.Measure(t.Text, t.Scale).Width <= width, $"'{t.Text}' runs past {width}"));
        Assert.Contains(texts, t => t.Part == "ticker_text" && t.Text.EndsWith("...", StringComparison.Ordinal));
        Assert.Contains(texts, t => t.Text == "built a floor");
    }

    [Theory]
    [InlineData(800, 600)]
    [InlineData(3440, 1440)]
    public void Us11_sc4_the_banner_is_centered(int width, int height)
    {
        var scene = Build(width, height, ColonyView.Empty);

        var box = scene.Primitives.OfType<PolygonPrimitive>().Single(p => p.Part == "banner_box");
        Assert.InRange(((box.Points.Min(p => p.X) + box.Points.Max(p => p.X)) / 2) - (width / 2), -1, 1);
    }

    [Theory]
    [InlineData(800, 600)]
    [InlineData(1920, 1080)]
    [InlineData(1080, 1920)]
    public void Us11_sc1_the_world_is_drawn_at_the_same_scale_and_place_at_any_size(int width, int height)
    {
        var world = Build(width, height).Primitives.Where(p => !ScreenKinds.Contains(p.Kind)).ToList();
        var standard = Build(SceneBuilder.Width, SceneBuilder.Height).Primitives.Where(p => !ScreenKinds.Contains(p.Kind)).ToList();

        Assert.Equal(standard, world);
    }

    [Fact]
    public void A_ticker_line_with_a_line_break_is_drawn_on_one_line()
    {
        TickerLine[] lines = [new("Hodor", "t1", "built\na floor", false)];

        var scene = SceneBuilder.Build(ColonyView.Empty, lines, SceneSize.Default);

        Assert.Equal(["built a floor"], scene.Primitives.OfType<TextPrimitive>().Where(t => t.Part == "ticker_text").Select(t => t.Text));
    }

    [Fact]
    public void Us11_sc5_the_default_size_gives_todays_scene()
    {
        var view = ColonyReader.Read(Fixture.Text("three-specs.json"));
        TickerLine[] lines = [new("Hodor", "t1", "built a floor", false)];

        Assert.Equal(SceneBuilder.Build(view, lines), SceneBuilder.Build(view, lines, new SceneSize(SceneBuilder.Width, SceneBuilder.Height)));
        Assert.Equal(new SceneSize(1280, 720), SceneSize.Default);
    }
}
