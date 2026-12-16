namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>Spec 004 User Story 3: see where an agent is working (FR-007), placeholder cutaway only.</summary>
public class Us3CutawayTests
{
    private static readonly FeatureView A = new("004-map-ui-shell", 4, "Map", "Planned", true, "solid", 4, 6, false, 0.4);
    private static readonly FeatureView B = new("005-agent-presence", 5, "Agents", "Planned", true, "solid", 2, 2, false, 0.5);

    [Fact]
    public void Sc1_Hodor_at_building_A_gives_A_a_cutaway_with_Hodor_inside_and_roofs_on_the_others()
    {
        var scene = Build(new AgentView("Hodor", "house:hodor", "construction-site:004-map-ui-shell"));

        Assert.Contains(Parts(scene, "building:004-map-ui-shell"), p => p == "cutaway");
        Assert.DoesNotContain("roof", Parts(scene, "building:004-map-ui-shell"));
        Assert.Contains("roof", Parts(scene, "building:005-agent-presence"));

        var tile = Layout.BuildingTile(0);
        var agent = AgentPoints(scene, "agent:hodor");
        Assert.NotEmpty(agent);
        Assert.All(agent, p => Assert.InRange(p.X, Layout.Project(tile.X, tile.Y + 2).X, Layout.Project(tile.X + 2, tile.Y).X));
    }

    [Fact]
    public void Sc1_the_agent_inside_is_drawn_after_the_building_and_named_by_its_initial()
    {
        var scene = Build(new AgentView("Hodor", "house:hodor", "construction-site:004-map-ui-shell"));
        var order = scene.Primitives.Select(p => p.ObjectId).ToList();

        Assert.True(LastBodyIndex(scene, "building:004-map-ui-shell") < order.IndexOf("agent:hodor"), "the agent is drawn before the building it is in");
        Assert.Contains(scene.Primitives.OfType<TextPrimitive>(), t => t.ObjectId == "agent:hodor" && t.Text == "H");
    }

    [Fact]
    public void Sc2_with_no_agent_at_a_building_every_roof_stays_and_each_agent_is_at_its_house()
    {
        var scene = Build(new AgentView("Hodor", "house:hodor", null), new AgentView("Floyd", "house:floyd", "house:floyd"));

        Assert.Contains("roof", Parts(scene, "building:004-map-ui-shell"));
        Assert.Contains("roof", Parts(scene, "building:005-agent-presence"));
        Assert.DoesNotContain(scene.Primitives, p => p.Part == "cutaway");
        AssertAtHouse(scene, "agent:hodor", 0);
        AssertAtHouse(scene, "agent:floyd", 1);
    }

    [Fact]
    public void An_agent_at_a_place_other_than_a_construction_site_stays_at_its_house()
    {
        var scene = Build(new AgentView("Hodor", "house:hodor", "farm:greenhouse"));

        Assert.DoesNotContain(scene.Primitives, p => p.Part == "cutaway");
        AssertAtHouse(scene, "agent:hodor", 0);
    }

    [Fact]
    public void An_agent_at_a_construction_site_with_no_matching_feature_stays_at_its_house()
    {
        var scene = Build(new AgentView("Hodor", "house:hodor", "construction-site:999-gone"));

        Assert.DoesNotContain(scene.Primitives, p => p.Part == "cutaway");
        AssertAtHouse(scene, "agent:hodor", 0);
    }

    private static Scene Build(params AgentView[] agents) =>
        SceneBuilder.Build(ColonyView.Empty with { Features = [A, B], Agents = agents });

    private static List<string> Parts(Scene scene, string objectId) =>
        scene.Primitives.Where(p => p.ObjectId == objectId).Select(p => p.Part).ToList();

    private static List<Point2> AgentPoints(Scene scene, string objectId) =>
        scene.Primitives.OfType<PolygonPrimitive>().Where(p => p.ObjectId == objectId).SelectMany(p => p.Points).ToList();

    private static int LastBodyIndex(Scene scene, string objectId)
    {
        var list = scene.Primitives.ToList();
        return list.FindLastIndex(p => p.ObjectId == objectId && p.Part is not ("label" or "label_box" or "progress_bar" or "progress_fill" or "progress_text"));
    }

    private static void AssertAtHouse(Scene scene, string agentId, int houseIndex)
    {
        var house = Layout.HouseTile(houseIndex);
        var points = AgentPoints(scene, agentId);
        Assert.NotEmpty(points);
        Assert.All(points, p => Assert.InRange(p.X, Layout.Project(house.X, house.Y + 2).X, Layout.Project(house.X + 2, house.Y).X));
    }
}
