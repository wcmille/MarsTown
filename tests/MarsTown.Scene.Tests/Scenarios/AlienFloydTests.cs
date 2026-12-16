namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// 009 T031 and T052 (FR-001, FR-002, FR-005, FR-010, FR-021): each Floyd is drawn at the site whose worktree is his
/// presence row's worktree, walks between the shared Floyd house and that site, and is drawn at the house otherwise.
/// </summary>
public class AlienFloydTests
{
    private const string AttackSite = "alien-attack-site";

    private static PresenceView Row(string animation, string? worktree, string? place = AttackSite, WalkView? walk = null, string? label = null) =>
        new(animation == "welding" ? "working" : animation, animation, place, false, walk, label) { WorktreePath = worktree, Branch = "b" };

    private static ColonyView View(string? at, params PresenceView[] rows) =>
        AlienSiteTests.With(sites: [AlienSiteTests.Site(0, "at_site", 0), AlienSiteTests.Site(1, "at_site", 0)]) with
        {
            Agents = [new AgentView("Floyd", "house:floyd", null) { Presence = [.. rows] }],
            PresenceAt = at,
        };

    private static Point2 Feet(Scene scene, string objectId)
    {
        var body = scene.Primitives.OfType<PolygonPrimitive>().First(p => p.ObjectId == objectId && p.Part is "agent" or "agent_lying");
        return body.Part == "agent" ? new Point2(body.Points[0].X + 6, body.Points[0].Y + 15) : new Point2(body.Points[0].X + 8, body.Points[0].Y + 7);
    }

    /// <summary>The house spot (the tile in front of the house), where a figure at the house stands; a sleeper lies inside since 005 US7.</summary>
    private static Point2 HouseFeet() => Presence.SleepingInHouseTests.HouseSpot(0);

    [Fact]
    public void A_working_Floyd_is_drawn_at_the_standing_spot_of_his_worktrees_site()
    {
        var scene = SceneBuilder.Build(View(null, Row("welding", "C:/WORK/1")), []);

        Assert.Equal(SceneBuilder.AlienFloydSpot(1), Feet(scene, "agent:floyd"));
    }

    [Fact]
    public void Two_Floyds_stand_at_their_own_sites_with_their_branch_labels()
    {
        var scene = SceneBuilder.Build(View(null, Row("welding", "C:/work/0", label: "Floyd (fix-a)"), Row("welding", "C:/work/1", label: "Floyd (fix-b)")), []);

        Assert.Equal(SceneBuilder.AlienFloydSpot(0), Feet(scene, "agent:floyd:0"));
        Assert.Equal(SceneBuilder.AlienFloydSpot(1), Feet(scene, "agent:floyd:1"));
        Assert.Equal(
            ["Floyd (fix-a)", "Floyd (fix-b)"],
            scene.Primitives.OfType<TextPrimitive>().Where(t => t.ObjectId.StartsWith("agent:floyd", StringComparison.Ordinal) && t.Part == "label").Select(t => t.Text));
    }

    [Fact]
    public void A_walking_Floyd_is_on_the_line_between_the_house_and_his_site_by_the_time_both_ways()
    {
        var house = HouseFeet();
        var spot = SceneBuilder.AlienFloydSpot(1);
        var walkOut = new WalkView("house:floyd", AttackSite, "2026-12-16T10:00:00.000Z", "2026-12-16T10:00:10.000Z");
        var walkHome = new WalkView(AttackSite, "house:floyd", "2026-12-16T10:00:00.000Z", "2026-12-16T10:00:10.000Z");

        var outward = Feet(SceneBuilder.Build(View("2026-12-16T10:00:05.000Z", Row("walking", "C:/work/1", walk: walkOut)), []), "agent:floyd");
        var homeward = Feet(SceneBuilder.Build(View("2026-12-16T10:00:10.000Z", Row("walking", "C:/work/1", place: "house:floyd", walk: walkHome)), []), "agent:floyd");

        Assert.Equal(new Point2((int)Math.Round((house.X + spot.X) / 2.0, MidpointRounding.AwayFromZero), (int)Math.Round((house.Y + spot.Y) / 2.0, MidpointRounding.AwayFromZero)), outward);
        Assert.Equal(house, homeward);
    }

    [Fact]
    public void A_Floyd_whose_worktree_has_no_site_or_no_worktree_is_at_the_house_and_a_sleeping_Floyd_is_inside_it()
    {
        var house = HouseFeet();

        Assert.Equal(house, Feet(SceneBuilder.Build(View(null, Row("welding", "C:/work/9")), []), "agent:floyd"));
        Assert.Equal(house, Feet(SceneBuilder.Build(View(null, Row("welding", null)), []), "agent:floyd"));
        Assert.True(Presence.SleepingInHouseTests.InsideEaves(0, Feet(SceneBuilder.Build(View(null, Row("sleeping", null, place: null)), []), "agent:floyd")));
    }

    [Fact]
    public void A_figure_at_another_non_building_place_still_stands_at_its_house()
    {
        var house = HouseFeet();

        Assert.Equal(house, Feet(SceneBuilder.Build(View(null, Row("welding", "C:/work/0", place: "research-facility")), []), "agent:floyd"));
    }

    [Fact]
    public void There_is_one_Floyd_house_however_many_Floyds_work()
    {
        var scene = SceneBuilder.Build(View(null, Row("welding", "C:/work/0"), Row("welding", "C:/work/1")), []);

        Assert.Single(scene.Primitives.Where(p => p.Kind == "house").Select(p => p.ObjectId).Distinct());
    }
}
