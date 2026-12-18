namespace MarsTown.Scene.Tests.Scenarios.Presence;

/// <summary>
/// Spec 005 User Story 6 and FR-003: the placeholder animations, drawn by code, and the roof cutaway driven by
/// <c>inside_building</c> (tasks T026, T027; research R7, R9).
/// </summary>
public class PresenceSceneTests
{
    private const string Site004 = "construction-site:004-map-ui-shell";
    private static readonly FeatureView A = new("004-map-ui-shell", 4, "Map", "Planned", true, "solid", 4, 6, false, 0.4);
    private static readonly FeatureView B = new("005-agent-presence", 5, "Agents", "Planned", true, "solid", 2, 2, false, 0.5);

    private static PresenceView Row(string animation, string? place = null, bool inside = false, WalkView? walk = null, string? label = null) =>
        new(animation switch
        {
            "welding" => "working",
            "standing_with_question_mark" => "waiting_for_decision",
            _ => animation,
        }, animation, place, inside, walk, label);

    private static AgentView Agent(string name, params PresenceView[] rows) =>
        new(name, "house:" + name.ToLowerInvariant(), null) { Presence = [.. rows] };

    private static Scene Build(string? at, params AgentView[] agents) =>
        SceneBuilder.Build(ColonyView.Empty with { Features = [A, B], Agents = agents, PresenceAt = at });

    private static List<Primitive> Of(Scene scene, string objectId) => [.. scene.Primitives.Where(p => p.ObjectId == objectId)];

    private static string? Tag(Scene scene, string objectId) =>
        Of(scene, objectId).OfType<TextPrimitive>().SingleOrDefault(t => t.Part == "state_tag")?.Text;

    /// <summary>The figure's feet: the agent body is a 12 x 13 box whose bottom is 2 pixels above the feet.</summary>
    private static Point2 Feet(Scene scene, string objectId)
    {
        var body = Of(scene, objectId).OfType<PolygonPrimitive>().First(p => p.Part is "agent" or "agent_lying");
        return body.Part == "agent" ? new Point2(body.Points[0].X + 6, body.Points[0].Y + 15) : new Point2(body.Points[0].X + 8, body.Points[0].Y + 7);
    }

    private static Point2 BuildingFeet(int index)
    {
        var tile = Layout.BuildingTile(index);
        return Layout.Project(tile.X + 1, tile.Y + 1);
    }

    private static Point2 HouseFeet(int index)
    {
        var house = Layout.HouseTile(index);
        var top = Layout.Project(house.X, house.Y + 1);
        return top with { Y = top.Y + (Layout.TileHeight / 2) };
    }

    [Fact]
    public void US8_a_walking_figure_is_drawn_at_the_draw_time_when_one_is_given()
    {
        var walk = new WalkView("house:hodor", Site004, "2026-12-16T10:00:00.000Z", "2026-12-16T10:00:10.000Z");
        var view = ColonyView.Empty with { Features = [A, B], Agents = [Agent("Hodor", Row("walking", Site004, walk: walk))], PresenceAt = walk.StartedAt };
        Scene At(double seconds) => SceneBuilder.Build(view, [], null, MarsTown.Scene.Sprites.EmptySpriteSet.Instance, SceneSize.Default,
            new Menu.SceneOptions { At = new DateTimeOffset(2026, 12, 16, 10, 0, 0, TimeSpan.Zero).AddSeconds(seconds) });

        Assert.Equal(Mid(HouseFeet(0), BuildingFeet(0)), Feet(At(5), "agent:hodor"));
        Assert.Equal(BuildingFeet(0), Feet(At(10), "agent:hodor"));
        Assert.Equal(At(3.2).Primitives, At(3.2).Primitives);
    }

    [Fact]
    public void US8_a_walking_figure_shows_four_frames_that_repeat_with_the_time()
    {
        var walk = new WalkView("house:hodor", Site004, "2026-12-16T10:00:00.000Z", "2026-12-16T10:00:10.000Z");
        var view = ColonyView.Empty with { Features = [A, B], Agents = [Agent("Hodor", Row("walking", Site004, walk: walk))], PresenceAt = walk.StartedAt };

        // The figure's own shape, relative to its shadow, so that its way along the walk does not count.
        string Frame(int milliseconds)
        {
            var scene = SceneBuilder.Build(view, [], null, MarsTown.Scene.Sprites.EmptySpriteSet.Instance, SceneSize.Default,
                new Menu.SceneOptions { At = new DateTimeOffset(2026, 12, 16, 10, 0, 0, TimeSpan.Zero).AddMilliseconds(milliseconds) });
            var parts = Of(scene, "agent:hodor").OfType<PolygonPrimitive>().Where(p => p.Part is "agent_shadow" or "agent" or "agent_leg").ToList();
            var origin = parts.Single(p => p.Part == "agent_shadow").Points[0];
            return string.Join(";", parts.Select(p => p.Part + ":" + string.Join(" ", p.Points.Select(q => $"{q.X - origin.X},{q.Y - origin.Y}"))));
        }

        var frames = Enumerable.Range(0, SceneBuilder.WalkFrames).Select(k => Frame(k * 125)).ToList();

        Assert.Equal(4, frames.Distinct().Count());
        Assert.Equal(frames[0], Frame(500));
        Assert.Equal(frames[1], Frame(1700));
    }

    private static Point2 Mid(Point2 a, Point2 b) => new((a.X + b.X) / 2, (a.Y + b.Y) / 2);

    [Fact]
    public void US6_3_Hodor_working_at_a_feature_building_is_drawn_welding_inside_it_with_the_roof_cut_away()
    {
        var scene = Build(null, Agent("Hodor", Row("welding", Site004, inside: true)));

        Assert.Contains(Of(scene, "building:004-map-ui-shell"), p => p.Part == "cutaway");
        Assert.DoesNotContain(Of(scene, "building:004-map-ui-shell"), p => p.Part == "roof");
        Assert.Contains(Of(scene, "agent:hodor"), p => p.Part == "spark");
        Assert.Equal("*", Tag(scene, "agent:hodor"));
        Assert.Equal(BuildingFeet(0), Feet(scene, "agent:hodor"));
    }

    [Fact]
    public void Each_placeholder_differs_by_shape_and_by_text_tag_not_by_color_alone()
    {
        var walk = new WalkView(Site004, "house:floyd", "2026-12-16T10:00:00.000Z", "2026-12-16T10:00:10.000Z");
        var scene = Build(
            "2026-12-16T10:00:05.000Z",
            Agent("Hodor", Row("welding", Site004, inside: true)),
            Agent("Floyd", Row("walking", walk: walk)),
            Agent("Wright", Row("sleeping")),
            Agent("Scrooge", Row("standing_with_question_mark", "construction-site:005-agent-presence", inside: true)));

        Assert.Equal(["*", ">>", "zZZ", "?"], new[] { "agent:hodor", "agent:floyd", "agent:wright", "agent:scrooge" }.Select(id => Tag(scene, id)));
        string[] shapes = ["spark", "footprint", "agent_lying", "wait_ring"];
        string[] ids = ["agent:hodor", "agent:floyd", "agent:wright", "agent:scrooge"];
        for (var i = 0; i < ids.Length; i++)
        {
            var parts = Of(scene, ids[i]).Select(p => p.Part).ToHashSet();
            Assert.Equal([shapes[i]], shapes.Where(parts.Contains));
        }
    }

    [Fact]
    public void A_sleeping_agent_lies_inside_its_house_with_zZZ_above_it_and_the_roof_cut_away()
    {
        // 005 US7 (2026-12-16) replaced "lies in front of its house": the sleeper is inside, the house open.
        var scene = Build(null, Agent("Hodor", Row("sleeping")));

        Assert.NotEqual(HouseFeet(0), Feet(scene, "agent:hodor"));
        Assert.True(SleepingInHouseTests.InsideEaves(0, Feet(scene, "agent:hodor")), "the sleeper is inside the house");
        var tag = Of(scene, "agent:hodor").OfType<TextPrimitive>().Single(t => t.Part == "state_tag");
        Assert.True(tag.Position.Y < HouseFeet(0).Y - 30, "zZZ is above the house");
        Assert.Contains(Of(scene, "house:hodor"), p => p.Part == "cutaway");
    }

    [Theory]
    [InlineData("2026-12-16T10:00:00.000Z", 0.0)]
    [InlineData("2026-12-16T10:00:05.000Z", 0.5)]
    [InlineData("2026-12-16T10:00:10.000Z", 1.0)]
    [InlineData("2026-12-16T10:01:00.000Z", 1.0)]
    public void A_walking_agent_is_drawn_along_the_straight_line_from_place_to_house_by_the_time(string at, double fraction)
    {
        var walk = new WalkView(Site004, "house:hodor", "2026-12-16T10:00:00.000Z", "2026-12-16T10:00:10.000Z");
        var scene = Build(at, Agent("Hodor", Row("walking", walk: walk)));

        var (from, to) = (BuildingFeet(0), HouseFeet(0));
        var expected = new Point2(
            from.X + (int)Math.Round((to.X - from.X) * fraction, MidpointRounding.AwayFromZero),
            from.Y + (int)Math.Round((to.Y - from.Y) * fraction, MidpointRounding.AwayFromZero));
        Assert.Equal(expected, Feet(scene, "agent:hodor"));
        Assert.Equal(3, Of(scene, "agent:hodor").Count(p => p.Part == "footprint"));
    }

    [Theory]
    [InlineData("2026-12-16T10:00:02.000Z")]
    [InlineData("2026-12-16T10:00:08.000Z")]
    public void A_walking_agent_is_drawn_after_the_building_and_the_house_it_walks_between(string at)
    {
        var walk = new WalkView(Site004, "house:hodor", "2026-12-16T10:00:00.000Z", "2026-12-16T10:00:10.000Z");
        var scene = Build(at, Agent("Hodor", Row("walking", walk: walk)));
        var list = scene.Primitives.ToList();
        int LastBody(string id) => list.FindLastIndex(p => p.ObjectId == id && p.Part is not ("label" or "label_box" or "progress_bar" or "progress_fill" or "progress_text"));

        var agent = list.FindIndex(p => p.ObjectId == "agent:hodor");
        Assert.True(LastBody("building:004-map-ui-shell") < agent, "the building is drawn over the walking agent");
        Assert.True(LastBody("house:hodor") < agent, "the house is drawn over the walking agent");
    }

    [Fact]
    public void An_agent_walking_in_to_a_building_leaves_its_roof_on_until_it_is_inside()
    {
        var walk = new WalkView("house:hodor", Site004, "2026-12-16T10:00:00.000Z", "2026-12-16T10:00:10.000Z");
        var scene = Build("2026-12-16T10:00:02.000Z", Agent("Hodor", Row("walking", Site004, walk: walk)));

        Assert.Contains(Of(scene, "building:004-map-ui-shell"), p => p.Part == "roof");
        Assert.DoesNotContain(scene.Primitives, p => p.Part == "cutaway");
    }

    [Fact]
    public void Waiting_for_a_decision_inside_a_building_also_cuts_the_roof_away()
    {
        var scene = Build(null, Agent("Hodor", Row("standing_with_question_mark", Site004, inside: true)));

        Assert.Contains(Of(scene, "building:004-map-ui-shell"), p => p.Part == "cutaway");
        Assert.Contains(Of(scene, "agent:hodor"), p => p.Part == "wait_ring" && p is PolygonPrimitive { Dashed: true });
        Assert.Equal(BuildingFeet(0), Feet(scene, "agent:hodor"));
    }

    [Fact]
    public void Working_at_a_place_the_map_does_not_draw_yet_stands_by_the_house_and_keeps_every_roof()
    {
        var scene = Build(null, Agent("Wright", Row("welding", "research-facility")));

        Assert.Equal(HouseFeet(0), Feet(scene, "agent:wright"));
        Assert.DoesNotContain(scene.Primitives, p => p.Part == "cutaway");
    }

    [Fact]
    public void Edge_the_same_agent_in_two_worktrees_is_drawn_twice_told_apart_by_its_label()
    {
        var scene = Build(
            null,
            Agent("Hodor", Row("welding", Site004, inside: true, label: "Hodor (b1)"), Row("welding", "construction-site:005-agent-presence", inside: true, label: "Hodor (b2)")));

        Assert.Equal(BuildingFeet(0), Feet(scene, "agent:hodor:0"));
        Assert.Equal(BuildingFeet(1), Feet(scene, "agent:hodor:1"));
        Assert.Contains(scene.WithHover("agent:hodor:0").Primitives, p => p is TextPrimitive { ObjectId: "agent:hodor:0", Part: "label", Text: "Hodor (b1)" });
        Assert.Contains(scene.WithHover("agent:hodor:1").Primitives, p => p is TextPrimitive { ObjectId: "agent:hodor:1", Part: "label", Text: "Hodor (b2)" });
    }

    [Fact]
    public void The_scene_is_the_same_for_the_same_input()
    {
        var walk = new WalkView(Site004, "house:hodor", "2026-12-16T10:00:00.000Z", "2026-12-16T10:00:10.000Z");

        Assert.Equal(
            Build("2026-12-16T10:00:03.000Z", Agent("Hodor", Row("walking", walk: walk))),
            Build("2026-12-16T10:00:03.000Z", Agent("Hodor", Row("walking", walk: walk))));
    }
}
