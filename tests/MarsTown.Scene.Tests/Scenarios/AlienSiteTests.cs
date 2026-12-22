namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// 009 T028 and T051: the alien attack sites as primitives (docs/mockups/2026-12-16/aliens.png, approved 2026-12-16).
/// Site k is object <c>alien-site:k</c> at <see cref="Layout.AlienSiteTile"/>(k); each alien is object
/// <c>alien:&lt;id&gt;</c>, kind <c>alien</c>, with its body part named by its state.
/// </summary>
public class AlienSiteTests
{
    private static readonly ColonyView Base = ColonyReader.Read(Fixture.Text("three-specs.json"));

    public static AlienShapeView Shape(string id, string state, int slot, bool stale = false, string worktree = "C:/repo", string branch = "main") =>
        new(id, state, state switch { "open" => "upright", "wounded" => "tilted", "dead" => "flat", _ => "outline" }, stale, "floyd_report", worktree, branch, slot);

    public static AlienSiteView Site(int index, string floyd, int count, params AlienShapeView[] shapes) =>
        new(index, shapes.FirstOrDefault()?.Worktree ?? $"C:/work/{index}", "main", floyd, count, OpenWounded(count, shapes), false, [.. shapes]);

    /// <summary>The label number: every alien when all drawn shapes are open or wounded (the cut ones are too), else the drawn active ones.</summary>
    private static int OpenWounded(int count, AlienShapeView[] shapes) =>
        shapes.All(s => s.State is "open" or "wounded") ? count : shapes.Count(s => s.State is "open" or "wounded");

    public static AlienShapeView[] Open(int count, string prefix = "41") =>
        [.. Enumerable.Range(0, count).Select(i => Shape($"{prefix}-{i}", "open", i))];

    public static ColonyView With(int hiddenSites = 0, int hiddenOpenWounded = 0, params AlienSiteView[] sites) =>
        Base with { Alien = new AlienSitesView(sites.Sum(s => s.Count), sites.Sum(s => s.OpenWounded), false, [.. sites], hiddenSites, hiddenOpenWounded) };

    private static List<Primitive> Of(Scene scene, string objectId) => [.. scene.Primitives.Where(p => p.ObjectId == objectId)];

    private static List<PolygonPrimitive> Bodies(Scene scene, string part) =>
        [.. scene.Primitives.OfType<PolygonPrimitive>().Where(p => p.Kind == "alien" && p.Part == part)];

    private static string? Count(Scene scene, int site) =>
        Of(scene, $"alien-site:{site}").OfType<TextPrimitive>().SingleOrDefault(t => t.Part == "alien_count")?.Text;

    [Fact]
    public void R15_without_an_aliens_section_nothing_of_a_site_is_drawn_and_the_scene_is_as_before()
    {
        var scene = SceneBuilder.Build(Base, []);

        Assert.DoesNotContain(scene.Primitives, p => p.Kind is "alien" or "alien-site");
        Assert.Equal(SceneBuilder.Build(Base with { Alien = null }, []), scene);
    }

    [Fact]
    public void Us1_sc4_three_open_aliens_give_the_site_ground_three_open_bodies_and_the_label_3()
    {
        var scene = SceneBuilder.Build(With(sites: Site(0, "at_site", 3, Open(3))), []);

        var ground = Assert.Single(Of(scene, "alien-site:0").OfType<PolygonPrimitive>(), p => p.Part == "alien_site");
        var tile = Layout.AlienSiteTile(0);
        Assert.Equal(
            [Layout.Project(tile.X, tile.Y), Layout.Project(tile.X + 4, tile.Y), Layout.Project(tile.X + 4, tile.Y + 4), Layout.Project(tile.X, tile.Y + 4)],
            ground.Points);
        Assert.True(ground.Dashed);
        Assert.Equal(3, Bodies(scene, "alien_open").Count);
        Assert.Equal(["alien:41-0", "alien:41-1", "alien:41-2"], Bodies(scene, "alien_open").Select(b => b.ObjectId));
        Assert.Equal("3", Count(scene, 0));
    }

    [Fact]
    public void Each_state_has_its_own_body_and_marks()
    {
        var scene = SceneBuilder.Build(
            With(sites: Site(0, "at_site", 5, Shape("o", "open", 0), Shape("w", "wounded", 1), Shape("d", "dead", 2), Shape("c", "closed", 3), Shape("s", "wounded", 4, stale: true))),
            []);

        Assert.Equal(["alien:o"], Bodies(scene, "alien_open").Select(b => b.ObjectId));
        Assert.Equal(["alien:w", "alien:s"], Bodies(scene, "alien_wounded").Select(b => b.ObjectId));
        Assert.Contains(Of(scene, "alien:w"), p => p.Part == "alien_cross");
        Assert.Equal(Fill.Solid, Assert.Single(Bodies(scene, "alien_dead")).Fill);
        Assert.Contains(Of(scene, "alien:d"), p => p.Part == "alien_tick");
        var closed = Assert.Single(Bodies(scene, "alien_closed"));
        Assert.Equal((Fill.Outline, true), (closed.Fill, closed.Dashed));
        Assert.Equal(Fill.Hatch, Assert.Single(Bodies(scene, "alien_stale")).Fill);
        Assert.Equal("alien:s", Bodies(scene, "alien_stale")[0].ObjectId);
    }

    [Fact]
    public void A_dead_alien_lies_flat_lower_and_wider_than_an_open_one_stands()
    {
        var scene = SceneBuilder.Build(With(sites: Site(0, "at_site", 2, Shape("o", "open", 0), Shape("d", "dead", 1))), []);

        static (int Width, int Height) Size(PolygonPrimitive p) => (p.Points.Max(q => q.X) - p.Points.Min(q => q.X), p.Points.Max(q => q.Y) - p.Points.Min(q => q.Y));
        var open = Size(Bodies(scene, "alien_open")[0]);
        var dead = Size(Bodies(scene, "alien_dead")[0]);

        Assert.True(dead.Width > open.Width && dead.Height < open.Height, $"open {open}, dead {dead}");
    }

    [Fact]
    public void Us1_sc5_twelve_shapes_and_the_label_20()
    {
        var scene = SceneBuilder.Build(With(sites: Site(0, "at_site", 20, Open(12))), []);

        Assert.Equal(12, Bodies(scene, "alien_open").Count);
        Assert.Equal("20", Count(scene, 0));
    }

    [Fact]
    public void Shapes_stand_at_their_slots_left_to_right_and_back_to_front()
    {
        var scene = SceneBuilder.Build(With(sites: Site(0, "at_site", 12, Open(12))), []);

        var spots = Enumerable.Range(0, 12).Select(i => SceneBuilder.AlienSlotSpot(0, i)).ToList();
        Assert.Equal(12, spots.Distinct().Count());
        Assert.True(spots[0].X < spots[1].X && spots[1].X < spots[2].X && spots[2].X < spots[3].X);
        Assert.True(spots[4].Y > spots[0].Y && spots[8].Y > spots[4].Y);
        var ground = Of(scene, "alien-site:0").OfType<PolygonPrimitive>().Single(p => p.Part == "alien_site");
        Assert.All(spots, s => Assert.True(Inside(ground.Points, s), $"{s} is off the site"));
        for (var i = 0; i < 12; i++)
        {
            var body = Bodies(scene, "alien_open").Single(b => b.ObjectId == $"alien:41-{i}");
            Assert.Equal(spots[i].Y, body.Points.Max(p => p.Y));
        }
    }

    [Fact]
    public void Us5_sc1_two_sites_have_their_own_ground_bodies_label_and_cap()
    {
        var scene = SceneBuilder.Build(
            With(sites: [Site(0, "at_site", 20, Open(12, "41")), Site(1, "at_site", 3, [.. Open(3, "52").Select(s => s with { Worktree = "C:/work/b" })])]),
            []);

        var tile1 = Layout.AlienSiteTile(1);
        Assert.Equal(Layout.Project(tile1.X, tile1.Y), Of(scene, "alien-site:1").OfType<PolygonPrimitive>().Single(p => p.Part == "alien_site").Points[0]);
        Assert.Equal(12, Bodies(scene, "alien_open").Count(b => b.ObjectId.StartsWith("alien:41-", StringComparison.Ordinal)));
        Assert.Equal(3, Bodies(scene, "alien_open").Count(b => b.ObjectId.StartsWith("alien:52-", StringComparison.Ordinal)));
        Assert.Equal(("20", "3"), (Count(scene, 0), Count(scene, 1)));
        Assert.All(Bodies(scene, "alien_open").Where(b => b.ObjectId.StartsWith("alien:52-", StringComparison.Ordinal)), b => Assert.True(b.Points.Max(p => p.Y) > SceneBuilder.AlienSlotSpot(0, 11).Y));
    }

    [Fact]
    public void Us5_sc6_the_last_drawn_site_shows_the_more_sites_chip_only_when_sites_are_hidden()
    {
        var sites = Enumerable.Range(0, 6).Select(i => Site(i, "at_site", 1, Shape($"{i}-0", "open", 0, worktree: $"C:/work/{i}"))).ToArray();

        var hidden = SceneBuilder.Build(With(2, 7, sites), []);
        var none = SceneBuilder.Build(With(0, 0, sites), []);

        Assert.Equal("+2 more sites (7 aliens)", Assert.Single(Of(hidden, "alien-site:5").OfType<TextPrimitive>(), t => t.Part == "alien_more").Text);
        Assert.DoesNotContain(none.Primitives, p => p.Part == "alien_more");
    }

    [Fact]
    public void Floyd_at_his_site_attacks_each_open_or_wounded_alien_and_a_hunting_site_shows_no_attack()
    {
        var attack = SceneBuilder.Build(With(sites: Site(0, "at_site", 3, Shape("o", "open", 0), Shape("w", "wounded", 1), Shape("d", "dead", 2))), []);
        var hunting = SceneBuilder.Build(With(sites: Site(0, "hunting", 1, Shape("o", "open", 0))), []);

        var lines = Of(attack, "alien-site:0").OfType<LinePrimitive>().Where(l => l.Part == "alien_attack").ToList();
        Assert.Equal(2, lines.Count);
        Assert.All(lines, l => Assert.Equal(SceneBuilder.AlienFloydSpot(0), l.From));
        Assert.DoesNotContain(hunting.Primitives, p => p.Part == "alien_attack");
    }

    [Fact]
    public void Hovering_an_alien_names_its_worktree_and_branch()
    {
        var view = With(sites: Site(0, "at_site", 1, Shape("41-0", "open", 0, worktree: "C:/work/a-parser", branch: "fix-parser")));
        var scene = SceneBuilder.Build(view, []);

        var spot = SceneBuilder.AlienSlotSpot(0, 0);

        // 018 FR-009: the priority follows; an alien nobody triaged reads Unknown.
        Assert.Equal("C:/work/a-parser \u00b7 fix-parser \u00b7 Unknown", Hover.At(scene, view, spot with { Y = spot.Y - 6 }));
    }

    [Fact]
    public void The_scene_is_a_pure_function_of_its_input()
    {
        var view = With(1, 4, Site(0, "at_site", 3, Open(3)), Site(1, "hunting", 0));

        Assert.Equal(SceneBuilder.Build(view, []), SceneBuilder.Build(view, []));
    }

    private static bool Inside(IReadOnlyList<Point2> polygon, Point2 p)
    {
        bool positive = false, negative = false;
        for (var i = 0; i < polygon.Count; i++)
        {
            var a = polygon[i];
            var b = polygon[(i + 1) % polygon.Count];
            var cross = ((long)(b.X - a.X) * (p.Y - a.Y)) - ((long)(b.Y - a.Y) * (p.X - a.X));
            positive |= cross > 0;
            negative |= cross < 0;
        }

        return !(positive && negative);
    }
}
