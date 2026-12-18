using MarsTown.Scene.Menu;
using MarsTown.Scene.Sprites;

namespace MarsTown.Scene.Tests.Scenarios.Presence;

/// <summary>
/// Spec 005 US9 (FR-025 to FR-027; task T060): outside the houses no two agents at one place, or in front of one house,
/// stand on the same ground point. Feet are read from the middle of each figure's shadow.
/// </summary>
public class AgentSpotTests
{
    private const string Site = "construction-site:004-map-ui-shell";
    private const string Now = "2026-12-16T10:00:05.000Z";
    private static readonly FeatureView A = new("004-map-ui-shell", 4, "Map", "Planned", true, "solid", 4, 6, false, 0.4);

    private static readonly AlienSitesView Aliens = new(1, 1, false, [new(0, "C:/w/00", "b", "at_site", 1, 1, false, [])], 0, 0);

    public static TheoryData<string> Places => new() { Site, "audit-office", "review-office", "colony-center", "farm", "alien-attack-site", "data-core" };

    private static PresenceView Row(string? place, int path, string animation = "welding", WalkView? walk = null) =>
        new(animation == "welding" ? "working" : animation, animation, place, false, walk, null)
        {
            // The alien site is found by the worktree, so every row there works in the site's worktree.
            WorktreePath = place == "alien-attack-site" ? "C:/w/00" : "C:/w/" + path.ToString("00", System.Globalization.CultureInfo.InvariantCulture),
        };

    private static AgentView Agent(string name, params PresenceView[] rows) =>
        new(name, "house:" + name.ToLowerInvariant(), null) { Presence = [.. rows], WorkplaceTypes = ["audit-office", "review-office"] };

    /// <summary><paramref name="count"/> rows at <paramref name="place"/>, shared between three agents; "house" is one agent with no drawn place.</summary>
    private static AgentView[] Crowd(string place, int count)
    {
        if (place == "data-core")
        {
            return [Agent("Hodor", [.. Enumerable.Range(0, count).Select(i => Row(place, i))])];
        }

        string[] names = ["Hodor", "Floyd", "Wright"];
        return [.. names.Select((name, a) => Agent(name, [.. Enumerable.Range(0, count).Where(i => i % 3 == a).Select(i => Row(place, i))])).Where(a => a.Presence.Count > 0)];
    }

    private static Scene Build(AgentView[] agents, int view = 0, string at = Now) => SceneBuilder.Build(
        ColonyView.Empty with { Features = [A], Agents = agents, PresenceAt = at, Alien = Aliens },
        [], null, EmptySpriteSet.Instance, SceneSize.Default, new SceneOptions { View = view });

    /// <summary>The feet of each agent figure by object id.</summary>
    private static SortedDictionary<string, Point2> Feet(Scene scene) => new(
        scene.Primitives.OfType<PolygonPrimitive>().Where(p => p.Part == "agent_shadow")
            .ToDictionary(p => p.ObjectId, p => new Point2((p.Points.Min(q => q.X) + p.Points.Max(q => q.X)) / 2, (p.Points.Min(q => q.Y) + p.Points.Max(q => q.Y)) / 2)),
        StringComparer.Ordinal);

    /// <summary>A screen offset as a ground offset in tiles, with the view's turn taken back out.</summary>
    private static (double X, double Y) Ground(Point2 offset, int view)
    {
        double a = offset.X / (Layout.TileWidth / 2.0), b = offset.Y / (Layout.TileHeight / 2.0);
        var (x, y) = ((a + b) / 2, (b - a) / 2);
        var angle = -view * Math.PI / 4;
        return ((x * Math.Cos(angle)) - (y * Math.Sin(angle)), (x * Math.Sin(angle)) + (y * Math.Cos(angle)));
    }

    /// <summary>Half the side of the square the spots of a place stay in, in tiles.</summary>
    private static double Reach(string place) => place switch { "data-core" => 0.5, "alien-attack-site" => 0.25, _ => 0.75 };

    [Theory]
    [MemberData(nameof(Places))]
    public void US9_no_two_agents_at_a_place_share_a_spot_and_all_stay_inside_it(string place)
    {
        for (var count = 1; count <= 12; count++)
        {
            var lone = Feet(Build(Crowd(place, 1))).Values.Single();
            var feet = Feet(Build(Crowd(place, count)));

            Assert.Equal(count, feet.Count);
            Assert.Equal(count, feet.Values.Distinct().Count());
            if (place != "farm")
            {
                Assert.All(feet.Values, p =>
                {
                    var (x, y) = Ground(new Point2(p.X - lone.X, p.Y - lone.Y), 0);
                    Assert.True(Math.Abs(x) <= Reach(place) && Math.Abs(y) <= Reach(place), $"{count} at {place}: ({x:0.00}, {y:0.00})");
                });
            }
        }
    }

    [Theory]
    [MemberData(nameof(Places))]
    public void US9_spots_do_not_depend_on_the_order_of_the_agents_and_repeat(string place)
    {
        var crowd = Crowd(place, 9);

        Assert.Equal(Feet(Build(crowd)), Feet(Build(crowd)));
        Assert.Equal(Feet(Build(crowd)), Feet(Build([.. crowd.Reverse()])));
    }

    [Theory]
    [MemberData(nameof(Places))]
    public void US9_spots_are_ground_points_that_turn_with_the_view(string place)
    {
        if (place == "farm")
        {
            return; // The farm keeps its tiles (014), turned by 004 T095.
        }

        var crowd = Crowd(place, 6);
        var flat = Feet(Build(crowd));
        var first = flat.Keys.First();

        for (var view = 1; view < 8; view++)
        {
            var turned = Feet(Build(crowd, view));
            Assert.Equal(6, turned.Values.Distinct().Count());
            foreach (var id in flat.Keys)
            {
                var (x0, y0) = Ground(new Point2(flat[id].X - flat[first].X, flat[id].Y - flat[first].Y), 0);
                var (x, y) = Ground(new Point2(turned[id].X - turned[first].X, turned[id].Y - turned[first].Y), view);
                Assert.True(Math.Abs(x - x0) < 0.15 && Math.Abs(y - y0) < 0.15, $"view {view}, {id}: ({x:0.00}, {y:0.00}) not ({x0:0.00}, {y0:0.00})");
            }
        }
    }

    [Fact]
    public void US9_a_lone_agent_stands_where_it_did()
    {
        Point2 Lone(string place) => Feet(Build([Agent("Hodor", Row(place, 0))])).Values.Single();
        var building = Layout.BuildingTile(0);
        var house = Layout.HouseTile(0);
        var farm = Layout.FarmFigureTile(0, Layout.FarmDepth(1));

        Assert.Equal(Layout.Project(building.X + 1, building.Y + 1), Lone(Site));
        Assert.Equal(Layout.Project(5, 3), Lone("audit-office"));
        Assert.Equal(Layout.Project(9, 3), Lone("review-office"));
        Assert.Equal(Layout.Project(1, 3), Lone("colony-center"));
        Assert.Equal(SleepingInHouseTests.HouseSpot(0), Lone("data-core"));
        Assert.Equal(SceneBuilder.AlienFloydSpot(0), Lone("alien-attack-site"));
        var top = Layout.Project(farm.X, farm.Y);
        Assert.Equal(top with { Y = top.Y + (Layout.TileHeight / 2) }, Lone("farm"));
        Assert.Equal(house, Layout.HouseTile(0));
    }

    [Fact]
    public void US9_an_agent_without_presence_rows_shares_the_building_without_standing_on_another()
    {
        var feet = Feet(Build([Agent("Hodor", Row(Site, 0)), new AgentView("Floyd", "house:floyd", Site)]));

        Assert.Equal(2, feet.Values.Distinct().Count());
    }

    [Fact]
    public void US9_a_walk_starts_and_ends_on_the_spot_the_agent_stands_on()
    {
        var walk = new WalkView(null, Site, "2026-12-16T10:00:00.000Z", "2026-12-16T10:00:10.000Z");
        AgentView Floyd(string animation, WalkView? w) => Agent("Floyd", Row(Site, 1, animation, w));
        var hodor = Agent("Hodor", Row(Site, 0));
        var standing = Feet(Build([hodor, Floyd("welding", null)]))["agent:floyd"];

        Assert.Equal(standing, Feet(Build([hodor, Floyd("walking", walk)], at: walk.EndsAt))["agent:floyd"]);
        var home = walk with { From = Site, To = "house:floyd" };
        Assert.Equal(standing, Feet(Build([hodor, Floyd("walking", home)], at: home.StartedAt))["agent:floyd"]);
    }

    [Fact]
    public void US9_an_agent_walking_away_or_still_arriving_leaves_a_lone_agent_where_it_stood()
    {
        var walk = new WalkView(Site, "house:floyd", "2026-12-16T10:00:00.000Z", "2026-12-16T10:00:10.000Z");
        var lone = Feet(Build([Agent("Hodor", Row(Site, 0))]))["agent:hodor"];

        foreach (var w in new[] { walk, walk with { From = "house:floyd", To = Site } })
        {
            var scene = Build([Agent("Hodor", Row(Site, 0)), Agent("Floyd", Row(Site, 1, "walking", w))]);
            Assert.Equal(lone, Feet(scene)["agent:hodor"]);
        }
    }

    [Fact]
    public void US9_sleepers_in_houses_do_not_move()
    {
        var alone = Feet(Build([Agent("Hodor", Row(null, 0, "sleeping"))]));
        var beside = Feet(Build([Agent("Hodor", Row(null, 0, "sleeping")), Agent("Floyd", Row(Site, 1))]));

        Assert.Equal(alone["agent:hodor"], beside["agent:hodor"]);
    }
}
