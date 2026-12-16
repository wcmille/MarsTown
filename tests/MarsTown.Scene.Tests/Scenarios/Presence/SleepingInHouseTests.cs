namespace MarsTown.Scene.Tests.Scenarios.Presence;

/// <summary>
/// Spec 005 User Story 7 (FR-017 to FR-023, SC-007; task T039): a sleeping row is drawn lying inside its agent's house,
/// whose roof is cut away (the dashed open roof line over a floor); one figure per house (developer, 2026-12-16).
/// Every other state is drawn outside and leaves the roof on.
/// </summary>
public class SleepingInHouseTests
{
    private const string Site004 = "construction-site:004-map-ui-shell";
    private const int HouseWallHeight = 20;
    private static readonly FeatureView A = new("004-map-ui-shell", 4, "Map", "Planned", true, "solid", 4, 6, false, 0.4);

    private static PresenceView Row(string animation, string? place = null, bool inside = false, WalkView? walk = null, string? path = null) =>
        new(animation switch
        {
            "welding" => "working",
            "standing_with_question_mark" => "waiting_for_decision",
            _ => animation,
        }, animation, place, inside, walk, path is null ? null : "Hodor (" + path + ")")
        { WorktreePath = path, Branch = path is null ? null : "b" };

    private static PresenceView Asleep(string? path = null) => Row("sleeping", path: path);

    private static AgentView Agent(string name, params PresenceView[] rows) =>
        new(name, "house:" + name.ToLowerInvariant(), null) { Presence = [.. rows] };

    private static ColonyView View(string? at, params AgentView[] agents) =>
        ColonyView.Empty with { Features = [A], Agents = agents, PresenceAt = at };

    private static Scene Build(string? at, params AgentView[] agents) => SceneBuilder.Build(View(at, agents));

    private static List<Primitive> Of(Scene scene, string objectId) => [.. scene.Primitives.Where(p => p.ObjectId == objectId)];

    private static int Count(Scene scene, string objectId, string part) => Of(scene, objectId).Count(p => p.Part == part);

    /// <summary>The figure's feet, as <c>PresenceSceneTests</c> reads them.</summary>
    private static Point2 Feet(Scene scene, string objectId)
    {
        var body = Of(scene, objectId).OfType<PolygonPrimitive>().First(p => p.Part is "agent" or "agent_lying");
        return body.Part == "agent" ? new Point2(body.Points[0].X + 6, body.Points[0].Y + 15) : new Point2(body.Points[0].X + 8, body.Points[0].Y + 7);
    }

    /// <summary>The tile in front of house <paramref name="index"/>, where a figure stands at the house.</summary>
    internal static Point2 HouseSpot(int index)
    {
        var house = Layout.HouseTile(index);
        var top = Layout.Project(house.X, house.Y + 1);
        return top with { Y = top.Y + (Layout.TileHeight / 2) };
    }

    /// <summary>The house's eaves diamond: its footprint raised by the wall height (top, right, bottom, left).</summary>
    internal static Point2[] Eaves(int index)
    {
        var t = Layout.HouseTile(index);
        Point2 Up(Point2 p) => p with { Y = p.Y - HouseWallHeight };
        return [Up(Layout.Project(t.X, t.Y)), Up(Layout.Project(t.X + 1, t.Y)), Up(Layout.Project(t.X + 1, t.Y + 1)), Up(Layout.Project(t.X, t.Y + 1))];
    }

    internal static bool InsideEaves(int index, Point2 p)
    {
        var e = Eaves(index);
        var center = new Point2(e[0].X, (e[0].Y + e[2].Y) / 2);
        return (Math.Abs(p.X - center.X) / (double)(Layout.TileWidth / 2)) + (Math.Abs(p.Y - center.Y) / (double)(Layout.TileHeight / 2)) < 1;
    }

    private static void AssertOpen(Scene scene, string house)
    {
        Assert.Equal(1, Count(scene, house, "cutaway"));
        Assert.Equal(1, Count(scene, house, "house_floor"));
        Assert.Equal(0, Count(scene, house, "roof"));
    }

    private static void AssertClosed(Scene scene, string house)
    {
        Assert.Equal(4, Count(scene, house, "roof"));
        Assert.Equal(0, Count(scene, house, "cutaway"));
        Assert.Equal(0, Count(scene, house, "house_floor"));
    }

    private static List<TextPrimitive> SleepTags(Scene scene) =>
        [.. scene.Primitives.OfType<TextPrimitive>().Where(t => t.Part == "state_tag" && t.Text.StartsWith("zZZ", StringComparison.Ordinal))];

    [Fact]
    public void US7_1_a_sleeper_lies_inside_its_house_the_roof_is_cut_away_and_zZZ_is_above_the_opening()
    {
        var scene = Build(null, Agent("Hodor", Asleep()));

        Assert.NotEqual(HouseSpot(0), Feet(scene, "agent:hodor"));
        Assert.True(InsideEaves(0, Feet(scene, "agent:hodor")), "the lying figure's feet are inside the eaves diamond");
        Assert.Contains(Of(scene, "agent:hodor"), p => p.Part == "agent_lying");
        AssertOpen(scene, "house:hodor");
        var tag = Assert.Single(SleepTags(scene));
        Assert.Equal("zZZ", tag.Text);
        Assert.True(tag.Position.Y + 7 < Eaves(0)[0].Y, "zZZ is above the house's eaves");
    }

    [Fact]
    public void US7_2_a_house_with_nobody_inside_keeps_its_roof_and_has_no_zZZ()
    {
        var scene = Build(null, Agent("Hodor", Row("welding", Site004, inside: true)));

        AssertClosed(scene, "house:hodor");
        Assert.Empty(SleepTags(scene));
    }

    [Theory]
    [InlineData("2026-12-16T10:00:00.000Z")]
    [InlineData("2026-12-16T10:00:05.000Z")]
    [InlineData("2026-12-16T10:00:10.000Z")]
    [InlineData("2026-12-16T10:05:00.000Z")]
    public void US7_3_a_walking_figure_is_outside_with_the_roof_on_at_any_moment_of_the_walk(string at)
    {
        var walk = new WalkView(Site004, "house:hodor", "2026-12-16T10:00:00.000Z", "2026-12-16T10:00:10.000Z");
        var scene = Build(at, Agent("Hodor", Row("walking", walk: walk)));

        AssertClosed(scene, "house:hodor");
        Assert.Contains(Of(scene, "agent:hodor"), p => p.Part == "agent");
        Assert.False(InsideEaves(0, Feet(scene, "agent:hodor")), "the walking figure is outside");
    }

    [Fact]
    public void US7_3_and_4_the_roof_opens_in_the_refresh_where_the_walk_ends_and_closes_when_the_walk_out_starts()
    {
        var home = new WalkView(Site004, "house:hodor", "2026-12-16T10:00:00.000Z", "2026-12-16T10:00:10.000Z");
        var atDoor = Build("2026-12-16T10:00:10.000Z", Agent("Hodor", Row("walking", walk: home)));
        var inside = Build("2026-12-16T10:00:10.000Z", Agent("Hodor", Asleep()));
        var outward = new WalkView("house:hodor", Site004, "2026-12-16T10:10:00.000Z", "2026-12-16T10:10:10.000Z");
        var leaving = Build("2026-12-16T10:10:00.000Z", Agent("Hodor", Row("walking", Site004, walk: outward)));

        Assert.Equal(HouseSpot(0), Feet(atDoor, "agent:hodor"));
        AssertClosed(atDoor, "house:hodor");
        AssertOpen(inside, "house:hodor");
        Assert.Equal(HouseSpot(0), Feet(leaving, "agent:hodor"));
        AssertClosed(leaving, "house:hodor");
    }

    [Fact]
    public void US7_5_two_sleeping_rows_of_one_agent_draw_one_figure_and_one_zZZ_in_one_open_house()
    {
        var scene = Build(null, Agent("Hodor", Asleep("C:/b"), Asleep("C:/a")), Agent("Floyd"));

        Assert.Single(scene.Primitives, p => p.Part == "agent_lying");
        Assert.Equal("zZZ", Assert.Single(SleepTags(scene)).Text);
        AssertOpen(scene, "house:hodor");
    }

    [Fact]
    public void US7_5_the_drawn_sleeper_is_the_first_row_in_worktree_path_order_a_row_with_no_path_first()
    {
        var withNoPath = Build(null, Agent("Hodor", Asleep("C:/b"), Asleep(), Asleep("C:/a")));
        var withPaths = Build(null, Agent("Hodor", Asleep("C:/b"), Asleep("C:/a"), Row("welding", Site004, inside: true, path: "C:/c")));

        Assert.Equal("agent:hodor:1", Assert.Single(withNoPath.Primitives, p => p.Part == "agent_lying").ObjectId);
        Assert.Equal("agent:hodor:1", Assert.Single(withPaths.Primitives, p => p.Part == "agent_lying").ObjectId);
        Assert.Contains(withPaths.Primitives, p => p.ObjectId == "agent:hodor:2" && p.Part == "spark");
    }

    [Fact]
    public void US7_6_Picards_house_keeps_its_roof_and_no_figure_of_his_is_inside()
    {
        var scene = Build(null, Agent("Picard", Row("welding", "colony-center")));

        AssertClosed(scene, "house:picard");
        Assert.DoesNotContain(scene.Primitives, p => p.Part == "agent_lying");
        // 004 US10 sc.2 (2026-12-16): the colony center is on the map, so Picard stands inside it, not at his house.
        Assert.Equal(Layout.Project(Layout.ColonyCenterTile.X + 1, Layout.ColonyCenterTile.Y + 1), Feet(scene, "agent:picard"));
    }

    [Fact]
    public void US7_7_an_agent_awake_at_its_house_with_a_note_stands_in_front_with_the_roof_on()
    {
        var scene = Build(null, Agent("Hodor", Row("welding", "research-facility")));

        Assert.Equal(HouseSpot(0), Feet(scene, "agent:hodor"));
        AssertClosed(scene, "house:hodor");
    }

    [Fact]
    public void US7_9_an_unreadable_house_keeps_its_dashed_look_and_is_never_opened()
    {
        var scene = SceneBuilder.Build(View(null, Agent("Broken", Asleep())) with
        {
            Warnings = [new WarningView("agent-name-missing", ".claude/agents/broken.md", "no name")],
        });

        Assert.Contains(Of(scene, "house:broken"), p => p.Part == "unreadable_mark");
        Assert.DoesNotContain(Of(scene, "house:broken"), p => p.Part is "cutaway" or "house_floor");
        Assert.DoesNotContain(scene.Primitives, p => p.Part == "agent_lying");
    }

    [Fact]
    public void US7_10_a_stale_colony_keeps_the_hatch_and_tag_over_the_open_roof_and_the_sleeper_is_drawn_over_them()
    {
        var scene = SceneBuilder.Build(View(null, Agent("Hodor", Asleep())) with { Warnings = [new WarningView("store-missing", null, "gone")] });
        var list = scene.Primitives.ToList();

        AssertOpen(scene, "house:hodor");
        Assert.Contains(Of(scene, "house:hodor"), p => p.Part == "stale_mark");
        Assert.Contains(Of(scene, "house:hodor"), p => p.Part == "stale_text");
        var lastHouseBody = list.FindLastIndex(p => p.ObjectId == "house:hodor" && p.Part is "stale_mark" or "cutaway" or "house_floor");
        Assert.True(lastHouseBody < list.FindIndex(p => p.ObjectId == "agent:hodor" && p.Part == "agent_lying"), "the sleeper is drawn over the house");
    }

    [Fact]
    public void Watney_and_an_agent_with_no_house_have_nothing_drawn_inside()
    {
        var scene = Build(null, new AgentView("Watney", "house:watney", null) { Presence = [Asleep()] }, new AgentView("Nomad", null, null) { Presence = [Asleep()] });

        Assert.DoesNotContain(scene.Primitives, p => p.Part is "agent_lying" or "cutaway" or "house_floor");
    }

    [Fact]
    public void D3_an_agent_with_no_presence_rows_stands_at_its_house_with_the_roof_on()
    {
        var scene = Build(null, new AgentView("Hodor", "house:hodor", null));

        Assert.Equal(HouseSpot(0), Feet(scene, "agent:hodor"));
        AssertClosed(scene, "house:hodor");
    }

    [Fact]
    public void Of_two_houses_only_the_one_with_a_sleeper_is_open()
    {
        var scene = Build(null, Agent("Hodor", Asleep()), Agent("Floyd", Row("welding", Site004, inside: true)));

        AssertOpen(scene, "house:hodor");
        AssertClosed(scene, "house:floyd");
        Assert.True(InsideEaves(0, Feet(scene, "agent:hodor")));
    }
}
