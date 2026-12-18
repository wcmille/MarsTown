using MarsTown.Scene.Menu;
using MarsTown.Scene.Sprites;

namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>004 US13 (FR-031): the town turns in 8 steps of 45 degrees about the middle of the map.</summary>
public class Us13RotationTests
{
    private static readonly int[] Views = [0, 1, 2, 3, 4, 5, 6, 7];

    public static TheoryData<int> EachView => new(Views);

    private static ColonyView Town() => Us12ColumnsTests.Colony(3, 6, AlienSiteTests.With(0, 0, AlienSiteTests.Site(0, "away", 0)).Alien) with
    {
        Agents =
        [
            new("Hodor", "house:hodor", "construction-site:f0"),
            new("Carol", "house:carol", null) { Presence = [new("sleeping", "sleeping", null, false, null, null)] },
            new("Wright", "house:wright", null),
            new("Scrooge", "house:scrooge", null) { WorkplaceTypes = ["audit-office"] },
            new("Xavier", "house:xavier", null) { WorkplaceTypes = ["review-office"] },
        ],
    };

    private static Scene Turned(ColonyView town, int view) =>
        SceneBuilder.Build(town, [], null, EmptySpriteSet.Instance, SceneSize.Default, new SceneOptions { View = view });

    private static Point2 Middle(IEnumerable<Point2> points)
    {
        var all = points.ToList();
        return new Point2((all.Min(p => p.X) + all.Max(p => p.X)) / 2, (all.Min(p => p.Y) + all.Max(p => p.Y)) / 2);
    }

    private static List<PolygonPrimitive> Parts(Scene scene, string id, string part) =>
        [.. scene.Primitives.OfType<PolygonPrimitive>().Where(p => p.ObjectId == id && p.Part == part)];

    private static Point2 Center(Scene scene, string id, string part) => Middle(Parts(scene, id, part).SelectMany(p => p.Points));

    private static void Near(Point2 expected, Point2 actual) =>
        Assert.True(Math.Abs(expected.X - actual.X) <= 1 && Math.Abs(expected.Y - actual.Y) <= 1, $"expected {expected}, got {actual}");

    [Fact]
    public void Sc1_view_0_is_todays_picture_and_8_steps_return_to_it()
    {
        var today = SceneText.Serialize(SceneBuilder.Build(Town(), []));

        Assert.Equal(today, SceneText.Serialize(Turned(Town(), 0)));
        Assert.Equal(today, SceneText.Serialize(Turned(Town(), 8)));
        Assert.Equal(SceneText.Serialize(Turned(Town(), 7)), SceneText.Serialize(Turned(Town(), -1)));
        Assert.NotEqual(today, SceneText.Serialize(Turned(Town(), 1)));
    }

    [Fact]
    public void Sc2_rotate_right_turns_the_town_clockwise_about_the_middle_of_the_map()
    {
        // Building 0 is left of the map's middle (640, 326); a quarter turn clockwise takes it above and right of it.
        Near(new Point2(432, 272), Center(Turned(Town(), 0), "building:f0", "lot"));
        Near(new Point2(748, 222), Center(Turned(Town(), 2), "building:f0", "lot"));
    }

    [Theory]
    [MemberData(nameof(EachView))]
    public void Spots_on_the_ground_turn_with_their_objects(int view)
    {
        var scene = Turned(Town(), view);
        var flat = Turned(Town(), 0);

        // The agent inside building 0 stands at the middle of its lot, the sleeper where it did relative to its house.
        Near(Center(scene, "building:f0", "lot"), Center(scene, "agent:hodor", "agent_shadow"));
        var before = Center(flat, "agent:carol", "agent_shadow");
        var house = Center(flat, "house:carol", "house_floor");
        var turned = Center(scene, "house:carol", "house_floor");
        Near(new Point2(turned.X + before.X - house.X, turned.Y + before.Y - house.Y), Center(scene, "agent:carol", "agent_shadow"));
        Near(Center(scene, "alien-site:0", "alien_site"), Center(scene, "alien-site:0", "alien_crater"));
    }

    [Theory]
    [MemberData(nameof(EachView))]
    public void Labels_stay_upright_and_screen_parts_stay_in_place(int view)
    {
        TickerLine[] ticker = [new("Hodor", "t1", "built", false)];
        var town = Town() with { Refusal = "banner" };
        var scene = SceneBuilder.Build(town, ticker, null, EmptySpriteSet.Instance, SceneSize.Default, new SceneOptions { View = view });
        var flat = SceneBuilder.Build(town, ticker);

        static string Screen(Scene s) => SceneText.Serialize(s with { Primitives = [.. s.Primitives.Where(p => p.Kind is "ticker" or "banner" or "background")] });
        Assert.Equal(Screen(flat), Screen(scene));
        static List<(string, int, int)> Boxes(Scene s) => [.. s.Labels.OfType<PolygonPrimitive>().Where(p => p.Part == "label_box")
            .Select(p => (p.ObjectId, p.Points.Max(q => q.X) - p.Points.Min(q => q.X), p.Points.Max(q => q.Y) - p.Points.Min(q => q.Y)))
            .Order()];
        Assert.Equal(Boxes(flat), Boxes(scene));
        Assert.All(scene.Labels.OfType<PolygonPrimitive>().Where(p => p.Part == "label_box"), p => Assert.Equal(p.Points[0].Y, p.Points[1].Y));
    }

    [Theory]
    [MemberData(nameof(EachView))]
    public void Sc4_only_the_walls_toward_the_viewer_are_drawn_outside_and_only_the_far_ones_inside(int view)
    {
        var scene = Turned(Town(), view);

        foreach (var (id, outside, floor, height) in new[] { ("building:f1", "floor_solid", "lot", 8), ("house:wright", "wall", "roof", 20) })
        {
            var center = Center(scene, id, floor);
            var walls = Parts(scene, id, outside).Where(p => p.Points.Count == 4 && p.Points[3].X == p.Points[0].X && p.Points[0].Y - p.Points[3].Y == height).ToList();

            // A footprint on its corner shows two walls, one seen face on shows one; the bottom edge is in front.
            Assert.Equal(view % 2 == 0 ? 2 : 1, walls.Count);
            if (id.StartsWith("building", StringComparison.Ordinal))
            {
                Assert.All(walls, w => Assert.True((w.Points[0].Y + w.Points[1].Y) / 2 > center.Y, $"{id} wall behind at view {view}"));
            }
        }

        var open = Center(scene, "building:f0", "lot");
        var back = Parts(scene, "building:f0", "back_wall");
        Assert.NotEmpty(back);
        Assert.All(back, w => Assert.True((w.Points[0].Y + w.Points[1].Y) / 2 < open.Y, $"back wall in front at view {view}"));
    }

    [Theory]
    [MemberData(nameof(EachView))]
    public void Nearer_footprints_are_drawn_over_farther_ones(int view)
    {
        var scene = Turned(Town(), view);
        var n = Layout.BuildingsPerRow(5);
        List<(string Id, Tile At, int Size)> footprints =
        [
            .. Enumerable.Range(0, 6).Select(i => ($"building:f{i}", Layout.BuildingTile(i, n), 2)),
            .. new[] { "hodor", "carol", "wright", "scrooge", "xavier" }.Select((a, i) => ($"house:{a}", Layout.HouseTile(i), 1)),
            ("alien-site:0", Layout.AlienSiteTile(0, n), 4),
            ("colony-center", Layout.ColonyCenterTile, 2),
            ("data-core", Layout.DataCoreTile, 1),
            ("workplace:audit-office", Layout.WorkplaceTile("audit-office")!.Value, 2),
            ("workplace:review-office", Layout.WorkplaceTile("review-office")!.Value, 2),
        ];

        // Toward the viewer on the ground: (1, 1) at view 0, turned back by the view's angle.
        var angle = view * Math.PI / 4;
        var (dx, dy) = (Math.Cos(angle) + Math.Sin(angle), Math.Cos(angle) - Math.Sin(angle));
        bool Behind((string Id, Tile At, int Size) a, (string Id, Tile At, int Size) b) =>
            (a.At.X + a.Size <= b.At.X && dx > 0.01) || (b.At.X + b.Size <= a.At.X && dx < -0.01)
            || (a.At.Y + a.Size <= b.At.Y && dy > 0.01) || (b.At.Y + b.Size <= a.At.Y && dy < -0.01);
        var drawn = scene.Primitives.Select(p => p.ObjectId).ToList();

        foreach (var a in footprints)
        {
            foreach (var b in footprints.Where(b => b.Id != a.Id && Behind(a, b) && !Behind(b, a)))
            {
                Assert.True(drawn.IndexOf(a.Id) < drawn.IndexOf(b.Id), $"{a.Id} is behind {b.Id} at view {view}");
            }
        }
    }

    [Theory]
    [MemberData(nameof(EachView))]
    public void Sc3_hover_names_the_object_drawn_under_the_mouse(int view)
    {
        var scene = Turned(Town(), view);

        foreach (var (id, part) in new[] { ("building:f1", "roof"), ("building:f5", "roof"), ("house:wright", "roof"), ("workplace:audit-office", "office_roof"), ("colony-center", "roof"), ("alien-site:0", "none") }.Where(x => x.Item2 != "none"))
        {
            Assert.Equal(id, Hover.ObjectAt(scene, Center(scene, id, part)));
        }
    }
}
