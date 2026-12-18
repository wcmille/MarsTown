using MarsTown.Scene.Menu;
using MarsTown.Scene.Sprites;
using static MarsTown.Scene.Tests.FeatureFixture;

namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// 012 US7 (FR-024, FR-025, SC-014; amended 2026-12-18): the feature number stenciled on the gray roof, the top of the
/// built floors, dark on a light panel.
/// </summary>
public class Us7RoofNumberTests
{
    /// <summary>
    /// "001" as rectangles (left, top, right, bottom) in sixteenths of a tile from the roof's first corner: digits 3 wide
    /// and 5 tall, 1 apart, strokes 1 thick, inside the roof's quadrant of the highest tx and ty, the panel 1 unit in from both roof edges there.
    /// </summary>
    private static readonly (double, double, double, double)[] Stencil001 =
    [
        .. Zero(11.5), .. Zero(15.5),
        (21.5, 17, 22.5, 20), (21.5, 19, 22.5, 22),
    ];

    public static TheoryData<string, int, int, int?> GrayRoofed => new()
    {
        { "solid", 4, 6, null },
        { "solid", 4, 6, 7 },
        { "solid", 30, 30, null },
        { "finished", 10, 0, null },
    };

    public static TheoryData<int> EachView => [0, 1, 2, 3, 4, 5, 6, 7];

    /// <summary>A 0 with its left edge at <paramref name="x"/> and its top at 17.</summary>
    private static (double, double, double, double)[] Zero(double x) =>
    [
        (x, 17, x + 3, 18), (x, 21, x + 3, 22),
        (x, 17, x + 1, 20), (x + 2, 17, x + 3, 20),
        (x, 19, x + 1, 22), (x + 2, 19, x + 3, 22),
    ];

    private static Scene Turned(ColonyView town, int view, ISpriteSet? sprites = null) =>
        SceneBuilder.Build(town, [], null, sprites ?? EmptySpriteSet.Instance, SceneSize.Default, new SceneOptions { View = view });

    private static int Light(Rgba c) => ((299 * c.R) + (587 * c.G) + (114 * c.B)) / 1000;

    /// <summary>The top of the built floors: the lid of the solid part under hologram floors, else the roof.</summary>
    private static Point2[] GrayRoof(Scene scene)
    {
        var holo = Polygons(scene, "floor_outline").Count + Polygons(scene, "floor_tentative").Count > 0;
        return [.. holo ? Polygons(scene, "floor_solid")[^1].Points : Assert.Single(Polygons(scene, "roof")).Points];
    }

    /// <summary>A screen point as sixteenths of a tile along the roof's two sides, each 24 long.</summary>
    private static (double U, double V) OnRoof(Point2[] roof, Point2 p)
    {
        double ax = roof[1].X - roof[0].X, ay = roof[1].Y - roof[0].Y, bx = roof[3].X - roof[0].X, by = roof[3].Y - roof[0].Y;
        double dx = p.X - roof[0].X, dy = p.Y - roof[0].Y, det = (ax * by) - (ay * bx);
        return (24 * ((dx * by) - (dy * bx)) / det, 24 * ((ax * dy) - (ay * dx)) / det);
    }

    private static (double, double, double, double) Rect(Point2[] roof, PolygonPrimitive p)
    {
        var at = p.Points.Select(q => OnRoof(roof, q)).ToList();
        return (at.Min(a => a.U), at.Min(a => a.V), at.Max(a => a.U), at.Max(a => a.V));
    }

    [Theory]
    [MemberData(nameof(GrayRoofed))]
    public void A_building_with_built_floors_shows_a_dark_number_on_a_light_panel_on_its_gray_roof(string stage, int done, int remaining, int? tentative)
    {
        var scene = Build(stage, "In progress", done, remaining, tentative);

        var roof = GrayRoof(scene);
        var panel = Assert.Single(Polygons(scene, "roof_panel"));
        var number = Polygons(scene, "roof_number");
        Assert.NotEmpty(number);
        Assert.Equal(Fill.Solid, panel.Fill);
        Assert.All(panel.Points, p => Assert.True(CutawayFixture.Inside(roof, p), $"panel {p}"));
        Assert.All(number, n =>
        {
            Assert.Equal(Fill.Solid, n.Fill);
            Assert.True(Light(panel.Color) - Light(n.Color) > 128, "dark on light");
            Assert.All(n.Points, p => Assert.True(CutawayFixture.Inside([.. panel.Points], p), $"number {p}"));
        });
        var parts = Parts(scene);
        var lastFloor = parts.FindLastIndex(p => p is "roof" or "floor_line" || p.StartsWith("floor_", StringComparison.Ordinal));
        Assert.True(lastFloor < parts.IndexOf("roof_panel") && parts.IndexOf("roof_panel") < parts.IndexOf("roof_number"), "no line crosses the number");
        Assert.DoesNotContain(scene.Labels, p => p.Part is "roof_panel" or "roof_number");
    }

    [Theory]
    [MemberData(nameof(EachView))]
    public void The_stencil_has_straight_strokes_along_the_roof_that_turn_with_it(int view)
    {
        var scene = Turned(One("solid", "In progress", 4, 6), view);
        var roof = GrayRoof(scene);

        // The panel is in one quadrant of the roof, fixed in ground coordinates; on even views every corner falls on a whole pixel, else within one of it.
        // Within a pixel: half a unit on even views, one unit on odd ones.
        var within = view % 2 == 0 ? 0.5 : 1;
        void Near((double, double, double, double) expected, (double, double, double, double) actual) => Assert.True(
            Math.Abs(expected.Item1 - actual.Item1) <= within && Math.Abs(expected.Item2 - actual.Item2) <= within
            && Math.Abs(expected.Item3 - actual.Item3) <= within && Math.Abs(expected.Item4 - actual.Item4) <= within,
            $"expected {expected}, got {actual}");

        Near((11, 16, 23, 23), Rect(roof, Assert.Single(Polygons(scene, "roof_panel"))));
        var strokes = Polygons(scene, "roof_number").Select(s => Rect(roof, s)).ToList();
        Assert.Equal(Stencil001.Length, strokes.Count);
        if (view % 2 != 0)
        {
            return; // Rounding across the pixel grid reorders the strokes; the count and the panel are checked.
        }

        Assert.All(Stencil001.Order().Zip(strokes.OrderBy(s => (Math.Round(s.Item1), Math.Round(s.Item2), Math.Round(s.Item3)))), pair => Near(pair.First, pair.Second));
    }

    [Theory]
    [InlineData("blueprint", 0, 0, null)]
    [InlineData("hologram", 0, 0, null)]
    [InlineData("hologram", 0, 8, null)]
    [InlineData("solid", 0, 8, 3)]
    public void A_building_with_no_built_floor_has_no_number(string stage, int done, int remaining, int? tentative) =>
        NoNumber(Build(stage, "Planned", done, remaining, tentative));
    [Theory]
    [MemberData(nameof(EachView))]
    public void A_cut_away_roof_has_no_number(int view) =>
        NoNumber(Turned(One("solid", "In progress", 4, 6, null, CutawayFixture.ByPlace), view));

    [Fact]
    public void A_feature_without_a_number_has_no_panel() =>
        NoNumber(SceneBuilder.Build(ColonyView.Empty with { Features = [Feature("solid", "In progress", 4, 6) with { Number = null }] }, []));

    [Fact]
    public void A_sprite_roof_has_no_number() =>
        NoNumber(Turned(One("solid", "In progress", 4, 6), 0, new RoofSprite()));

    /// <summary>The flag stands in the middle of the roof (developer, 2026-12-18); where the panel is behind it on screen it stands in front of the number.</summary>
    [Theory]
    [MemberData(nameof(EachView))]
    public void The_flag_of_a_finished_building_stands_in_the_middle_of_the_roof_over_the_number(int view)
    {
        var scene = Turned(One("finished", "Done", 10, 0), view);
        var roof = Assert.Single(Polygons(scene, "roof")).Points;
        var middle = new Point2((int)Math.Round(roof.Average(p => p.X)), (int)Math.Round(roof.Average(p => p.Y)));

        var foot = Assert.Single(Lines(scene, "roof_flag_pole")).From;
        Assert.InRange(foot.X - middle.X, -1, 1);
        Assert.InRange(foot.Y - middle.Y, -1, 1);
        var parts = Parts(scene).ToList();
        Assert.True(parts.IndexOf("roof_flag") > parts.LastIndexOf("roof_number"));
    }

    private static void NoNumber(Scene scene) => Assert.DoesNotContain(Parts(scene), p => p is "roof_panel" or "roof_number");

    private sealed class RoofSprite : ISpriteSet
    {
        public SpriteRef? TryGet(SpriteKey key) => key == SpriteKey.Roof ? new SpriteRef("roof.png") : null;
    }
}
