namespace MarsTown.Scene.Tests.Pins;

/// <summary>
/// Pins "an agent is at work at a place" (a presence row there that is neither walking nor sleeping) in its three
/// copies before they are merged: Scrooge auditing in a building's hover text (014 T039), an office drawn open with
/// its cutaway (012 FR-022), and the colony center drawn open and naming Picard (004 US10).
/// </summary>
public class AtWorkPinTests
{
    private const string Site = "construction-site:004-map-ui-shell";
    private static readonly FeatureView Feature = new("004-map-ui-shell", 4, "Map", "Planned", true, "solid", 4, 6, false, 0.4);

    private static AgentView Agent(string name, string[] types, params PresenceView[] rows) =>
        new(name, "house:" + name.ToLowerInvariant(), null) { WorkplaceTypes = [.. types], Presence = [.. rows] };

    private static PresenceView Row(string animation, string place) => new("working", animation, place, true, null, null);

    private static IEnumerable<string> Parts(Scene scene, string objectId) =>
        scene.Primitives.Where(p => p.ObjectId == objectId).Select(p => p.Part);

    private static string BuildingHover(params AgentView[] agents)
    {
        var view = ColonyView.Empty with { Features = [Feature], Agents = [.. agents] };
        var tile = Layout.BuildingTile(0);
        var wall = Layout.Project(tile.X + 1, tile.Y + 2) with { Y = Layout.Project(tile.X + 1, tile.Y + 2).Y - 6 };
        return Hover.At(SceneBuilder.Build(view), view, wall)!;
    }

    [Theory]
    [InlineData("welding")]
    [InlineData("standing_with_question_mark")]
    public void Scrooge_at_work_in_a_building_is_named_in_its_hover_text(string animation)
    {
        Assert.Equal("004 Map · 10 tasks · Scrooge auditing", BuildingHover(Agent("Scrooge", ["audit-office"], Row(animation, Site))));
    }

    [Theory]
    [InlineData("walking")]
    [InlineData("sleeping")]
    public void Scrooge_walking_or_sleeping_is_not_auditing(string animation)
    {
        Assert.Equal("004 Map · 10 tasks", BuildingHover(Agent("Scrooge", ["audit-office"], Row(animation, Site))));
    }

    [Fact]
    public void Scrooge_at_work_elsewhere_or_another_agent_at_the_building_is_not_auditing()
    {
        Assert.Equal("004 Map · 10 tasks", BuildingHover(Agent("Scrooge", ["audit-office"], Row("welding", "construction-site:other"))));
        Assert.Equal("004 Map · 10 tasks", BuildingHover(Agent("Hodor", [], Row("welding", Site))));
    }

    private static IEnumerable<string> ReviewOffice(params AgentView[] agents) =>
        Parts(SceneBuilder.Build(ColonyView.Empty with { Agents = [.. agents] }), "workplace:review-office");

    [Theory]
    [InlineData("Xavier", "welding")]
    [InlineData("Xavier", "standing_with_question_mark")]
    [InlineData("Picard", "welding")]
    public void An_office_with_an_agent_at_work_inside_is_drawn_open(string name, string animation)
    {
        var parts = ReviewOffice(Agent("Xavier", ["review-office"]), Agent(name, [], Row(animation, "review-office"))).ToList();

        Assert.Contains("cutaway", parts);
        Assert.DoesNotContain("office_roof", parts);
    }

    [Theory]
    [InlineData("walking", "review-office")]
    [InlineData("sleeping", "review-office")]
    [InlineData("welding", "audit-office")]
    public void An_office_with_no_one_at_work_inside_keeps_its_roof(string animation, string place)
    {
        var parts = ReviewOffice(Agent("Xavier", ["review-office"], Row(animation, place))).ToList();

        Assert.Contains("office_roof", parts);
        Assert.DoesNotContain("cutaway", parts);
    }

    private static (List<string> Parts, string Label) ColonyCenter(params AgentView[] agents)
    {
        var scene = SceneBuilder.Build(ColonyView.Empty with { Agents = [.. agents] });
        var label = scene.Labels.OfType<TextPrimitive>().Single(t => t.ObjectId == "colony-center" && t.Part == "label").Text;
        return ([.. Parts(scene, "colony-center")], label);
    }

    [Theory]
    [InlineData("welding")]
    [InlineData("standing_with_question_mark")]
    public void Picard_at_work_in_the_colony_center_opens_it_and_is_named(string animation)
    {
        var (parts, label) = ColonyCenter(Agent("Picard", [], Row(animation, "colony-center")));

        Assert.Contains("cutaway", parts);
        Assert.DoesNotContain("roof", parts);
        Assert.Equal("Colony center · Picard", label);
    }

    [Fact]
    public void Another_agent_at_work_in_the_colony_center_opens_it_without_a_name()
    {
        var (parts, label) = ColonyCenter(Agent("Hodor", [], Row("welding", "colony-center")));

        Assert.Contains("cutaway", parts);
        Assert.Equal("Colony center", label);
    }

    [Theory]
    [InlineData("walking", "colony-center")]
    [InlineData("sleeping", "colony-center")]
    [InlineData("welding", "review-office")]
    public void Picard_walking_sleeping_or_elsewhere_leaves_the_colony_center_roofed(string animation, string place)
    {
        var (parts, label) = ColonyCenter(Agent("Picard", [], Row(animation, place)));

        Assert.Contains("roof", parts);
        Assert.DoesNotContain("cutaway", parts);
        Assert.Equal("Colony center", label);
    }
}
