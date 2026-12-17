using MarsTown.Scene.Menu;

namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>016 T027 (US1 sc.1 to sc.3, FR-001 to FR-003): the menu button at the left end of the text log.</summary>
public sealed class MenuButtonTests
{
    private static readonly TickerLine[] Lines =
    [
        new("Hodor", "t1", "built a floor of a building with a rather long line of text that goes on and on past the right edge of the window at the smallest size", false),
        new(Ticker.Watney, "t2", "noted", true),
    ];

    internal static Scene Build(MenuState menu, SceneSize size) =>
        SceneBuilder.Build(ColonyReader.Read(Fixture.Text("three-specs.json")), Lines, null, MarsTown.Scene.Sprites.EmptySpriteSet.Instance, size, new SceneOptions { ProjectMenu = menu });

    private static MenuState Closed(bool hover = false) => MenuState.Closed(@"C:\GitProjects") with { ButtonHover = hover };

    private static Bounds BoxOf(IEnumerable<Point2> points) =>
        new(points.Min(p => p.X), points.Min(p => p.Y), points.Max(p => p.X), points.Max(p => p.Y));

    [Fact]
    public void At_1280_by_720_the_button_is_a_68_px_square_at_the_bottom_left_with_three_bars()
    {
        var scene = Build(Closed(), SceneSize.Default);

        var button = Assert.Single(scene.Primitives.OfType<PolygonPrimitive>(), p => p.Part == "menu_button");
        Assert.Equal(new Bounds(0, 652, 68, 720), BoxOf(button.Points));
        Assert.Equal("menu:button", button.ObjectId);
        Assert.Equal(MenuLayout.Kind, button.Kind);
        var bars = scene.Primitives.OfType<PolygonPrimitive>().Where(p => p.Part == "menu_bar").ToList();
        Assert.Equal(3, bars.Count);
        Assert.All(bars, b => Assert.Equal("menu:button", b.ObjectId));
        Assert.All(bars, b => Assert.True(new Bounds(0, 652, 69, 721).Contains(new Point2(BoxOf(b.Points).Left, BoxOf(b.Points).Top))));
    }

    [Theory]
    [InlineData(1280, 720)]
    [InlineData(1920, 1080)]
    [InlineData(640, 480)]
    [InlineData(3440, 1440)]
    public void The_ticker_starts_right_of_the_button_and_stays_inside_the_window(int width, int height)
    {
        var size = new SceneSize(width, height);
        var scene = Build(Closed(), size);

        var button = scene.Primitives.OfType<PolygonPrimitive>().Single(p => p.Part == "menu_button");
        Assert.Equal(new Bounds(0, height - 68, 68, height), BoxOf(button.Points));
        var texts = scene.Primitives.OfType<TextPrimitive>().Where(p => p.Kind == "ticker").ToList();
        Assert.NotEmpty(texts);
        Assert.All(texts, t => Assert.True(t.Position.X >= 68, $"{t.Text} starts at {t.Position.X}"));
        Assert.All(texts, t => Assert.True(t.Position.X + BitmapFont.Measure(t.Text, t.Scale).Width <= width, $"{t.Text} ends past {width}"));
        var strip = scene.Primitives.OfType<PolygonPrimitive>().Single(p => p.Part == "ticker_strip");
        Assert.True(BoxOf(strip.Points).Left >= 68);
        Assert.True(BoxOf(strip.Points).Right <= width);
    }

    [Fact]
    public void The_map_area_is_unchanged_by_the_button()
    {
        var view = ColonyReader.Read(Fixture.Text("three-specs.json"));
        var plain = SceneBuilder.Build(view, Lines, null, MarsTown.Scene.Sprites.EmptySpriteSet.Instance, SceneSize.Default);
        var menu = Build(Closed(), SceneSize.Default);

        Assert.Equal(plain.MapArea, menu.MapArea);
        Assert.Equal(plain.Primitives.Where(p => p.Kind is not ("ticker" or MenuLayout.Kind)), menu.Primitives.Where(p => p.Kind is not ("ticker" or MenuLayout.Kind)));
    }

    [Fact]
    public void Hover_differs_in_parts_or_sizes_not_only_in_fill_and_names_Projects()
    {
        static IEnumerable<string> Shape(Scene scene) => scene.Primitives
            .Where(p => p.ObjectId == "menu:button")
            .Select(p => p is PolygonPrimitive poly ? $"{poly.Part} {BoxOf(poly.Points)} {poly.Fill} {poly.Dashed}" : p.Part);

        var plain = Build(Closed(), SceneSize.Default);
        var hover = Build(Closed(hover: true), SceneSize.Default);

        Assert.NotEqual(Shape(plain), Shape(hover));
        Assert.Contains(hover.Primitives.OfType<TextPrimitive>(), t => t.Text == "Projects");
        Assert.DoesNotContain(plain.Primitives.OfType<TextPrimitive>(), t => t.Text == "Projects");
    }

    [Fact]
    public void The_button_is_drawn_even_with_no_ticker_lines()
    {
        var scene = SceneBuilder.Build(ColonyView.Empty, [], null, MarsTown.Scene.Sprites.EmptySpriteSet.Instance, SceneSize.Default, new SceneOptions { ProjectMenu = Closed() });

        Assert.Single(scene.Primitives.OfType<PolygonPrimitive>(), p => p.Part == "menu_button");
    }
}
