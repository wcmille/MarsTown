using MarsTown.Scene.Menu;
using MarsTown.Scene.Sprites;
using static MarsTown.Scene.Tests.FeatureFixture;

namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>012 US7 (FR-024, FR-025, SC-014): the feature number stenciled on each roof, dark on a light panel.</summary>
public class Us7RoofNumberTests
{
    /// <summary>The stenciled "001" at the middle of each cell: a horizontal bar is broken in its middle column.</summary>
    private static readonly string[] Stencil001 =
    [
        "1111 1111 0010",
        "1001 1001 0110",
        "1001 1001 0010",
        "1001 1001 0010",
        "1111 1111 0111",
    ];

    public static TheoryData<string, int, int, int?> Roofed => new()
    {
        { "hologram", 0, 8, null },
        { "solid", 4, 6, null },
        { "solid", 4, 6, 7 },
        { "finished", 10, 0, null },
    };

    public static TheoryData<int> EachView => [0, 1, 2, 3, 4, 5, 6, 7];

    private static Scene Turned(ColonyView town, int view, ISpriteSet? sprites = null) =>
        SceneBuilder.Build(town, [], null, sprites ?? EmptySpriteSet.Instance, SceneSize.Default, new SceneOptions { View = view });

    private static int Light(Rgba c) => ((299 * c.R) + (587 * c.G) + (114 * c.B)) / 1000;

    [Theory]
    [MemberData(nameof(Roofed))]
    public void A_roofed_building_shows_a_dark_number_on_a_light_panel_inside_its_roof(string stage, int done, int remaining, int? tentative)
    {
        var scene = Build(stage, "In progress", done, remaining, tentative);

        var roof = Assert.Single(Polygons(scene, "roof"));
        var panel = Assert.Single(Polygons(scene, "roof_panel"));
        var number = Polygons(scene, "roof_number");
        Assert.NotEmpty(number);
        Assert.Equal(Fill.Solid, panel.Fill);
        Assert.All(panel.Points, p => Assert.True(CutawayFixture.Inside([.. roof.Points], p), $"panel {p}"));
        Assert.All(number, n =>
        {
            Assert.Equal(Fill.Solid, n.Fill);
            Assert.True(Light(panel.Color) - Light(n.Color) > 128, "dark on light");
            Assert.All(n.Points, p => Assert.True(CutawayFixture.Inside([.. panel.Points], p), $"number {p}"));
        });
        var parts = Parts(scene);
        Assert.True(parts.IndexOf("roof") < parts.IndexOf("roof_panel") && parts.IndexOf("roof_panel") < parts.IndexOf("roof_number"));
        Assert.DoesNotContain(scene.Labels, p => p.Part is "roof_panel" or "roof_number");
    }

    [Theory]
    [MemberData(nameof(EachView))]
    public void The_stencil_reads_the_feature_number_and_turns_with_the_roof(int view)
    {
        var scene = Turned(One("solid", "In progress", 4, 6), view);
        var roof = Assert.Single(Polygons(scene, "roof")).Points.ToArray();
        var number = Polygons(scene, "roof_number");
        var panel = Assert.Single(Polygons(scene, "roof_panel")).Points.ToArray();

        // The roof is 1.5 tiles square; the panel of the 4 by 5 digits is 15 by 6 cells, 95 percent of the side, about the middle.
        const double cell = 0.95 * 1.5 / 15;
        Point2 At(double column, double line)
        {
            var (u, v) = (0.75 + ((column - 7.5) * cell), 0.75 + ((line - 3) * cell));
            return new(
                (int)Math.Round(roof[0].X + ((roof[1].X - roof[0].X) * u / 1.5) + ((roof[3].X - roof[0].X) * v / 1.5)),
                (int)Math.Round(roof[0].Y + ((roof[1].Y - roof[0].Y) * u / 1.5) + ((roof[3].Y - roof[0].Y) * v / 1.5)));
        }

        Point2[] corners = [At(0, 0), At(15, 0), At(15, 6), At(0, 6)];
        Assert.All(corners.Zip(panel), c => Assert.True(Math.Abs(c.First.X - c.Second.X) <= 2 && Math.Abs(c.First.Y - c.Second.Y) <= 2, $"{c.First} {c.Second}"));

        if (view != 0)
        {
            return; // Cell probes need the whole-pixel corners of view 0.
        }

        bool Inked(double column, double line) => number.Any(n => CutawayFixture.Inside([.. n.Points], At(column, line)));
        var drawn = Enumerable.Range(0, 5).Select(row => new string([.. Enumerable.Range(0, 14).Select(col =>
            col % 5 == 4 ? ' ' : Inked(col + 1, row + 1) ? '1' : '0')])).ToArray();
        Assert.Equal(Stencil001, drawn);

        // The stencil's gap: the top bar of the first 0 is inked close to its middle on both sides and not in it.
        // Columns count from the panel's left edge, half a cell before the first digit.
        Assert.True(Inked(2, 1) && Inked(3, 1), "the bar on both sides");
        Assert.False(Inked(2.5, 1), "the gap");
    }

    [Theory]
    [InlineData("blueprint", 0, 0)]
    [InlineData("hologram", 0, 0)]
    public void A_building_with_no_roof_yet_has_no_number(string stage, int done, int remaining) =>
        NoNumber(Build(stage, "Planned", done, remaining));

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

    [Theory]
    [MemberData(nameof(EachView))]
    public void The_flag_of_a_finished_building_stands_clear_of_the_panel(int view)
    {
        var scene = Turned(One("finished", "Done", 10, 0), view);
        var panel = Assert.Single(Polygons(scene, "roof_panel")).Points.ToArray();

        var pole = Assert.Single(Lines(scene, "roof_flag_pole"));
        Assert.False(CutawayFixture.Inside(panel, pole.From), $"pole {pole.From}");
        Assert.All(Assert.Single(Polygons(scene, "roof_flag")).Points, p => Assert.False(CutawayFixture.Inside(panel, p), $"flag {p}"));
    }

    private static void NoNumber(Scene scene) => Assert.DoesNotContain(Parts(scene), p => p is "roof_panel" or "roof_number");

    private sealed class RoofSprite : ISpriteSet
    {
        public SpriteRef? TryGet(SpriteKey key) => key == SpriteKey.Roof ? new SpriteRef("roof.png") : null;
    }
}
