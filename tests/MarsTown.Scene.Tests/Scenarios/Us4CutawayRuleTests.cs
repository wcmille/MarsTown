using static MarsTown.Scene.Tests.FeatureFixture;

namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// Spec 012 User Story 4 (T015): a cutaway only on a building with a roof, that is with tasks (FR-008, SC-005). The
/// cutaway stays 004's dashed placeholder until the developer approves a mockup of the real one (T018, DECIDED).
/// </summary>
public class Us4CutawayRuleTests
{
    private const string Site = "construction-site:001-a";

    public static TheoryData<bool> ByPlaceOrPresence => [false, true];

    [Theory]
    [MemberData(nameof(ByPlaceOrPresence))]
    public void Sc1_an_agent_at_a_blueprint_is_drawn_with_no_cutaway(bool presence)
    {
        var scene = Build("blueprint", "Planned", 0, 0, null, Hodor(presence));

        Assert.DoesNotContain("cutaway", Parts(scene));
        Assert.Single(Polygons(scene, "blueprint"));
        Assert.NotEmpty(Of(scene, "agent:hodor"));
    }

    [Theory]
    [MemberData(nameof(ByPlaceOrPresence))]
    public void Sc1_an_agent_at_a_hologram_is_drawn_with_no_cutaway_and_the_outline_top_stays(bool presence)
    {
        var scene = Build("hologram", "Draft", 0, 0, null, Hodor(presence));

        Assert.DoesNotContain("cutaway", Parts(scene));
        Assert.Equal(3, Polygons(scene, "floor_hologram").Count);
        Assert.NotEmpty(Of(scene, "agent:hodor"));
    }

    [Theory]
    [MemberData(nameof(ByPlaceOrPresence))]
    public void Sc2_an_agent_at_an_annotated_hologram_with_progress_0_gives_a_cutaway_over_the_outline(bool presence)
    {
        var scene = Build("annotated-hologram", "Draft", 0, 8, null, Hodor(presence));

        Assert.Single(Polygons(scene, "cutaway"));
        Assert.DoesNotContain("roof", Parts(scene));
        Assert.Equal(8, FloorsOf(scene, "back_wall")); // 012 FR-021: the outline floors stand as back walls
    }

    [Theory]
    [MemberData(nameof(ByPlaceOrPresence))]
    public void Sc2_an_agent_at_a_solid_building_gives_a_cutaway(bool presence)
    {
        var scene = Build("solid", "Draft", 4, 6, null, Hodor(presence));

        Assert.Single(Polygons(scene, "cutaway"));
        Assert.DoesNotContain("roof", Parts(scene));
    }

    [Fact]
    public void Two_buildings_with_one_agent_give_one_cutaway()
    {
        var view = ColonyView.Empty with
        {
            Features = [Feature("solid", "Draft", 2, 2), Feature("solid", "Draft", 2, 2, id: "002-b", number: 2)],
            Agents = [Hodor(false)],
        };

        Assert.Single(SceneBuilder.Build(view, []).Primitives, p => p.Part == "cutaway");
    }

    private static AgentView Hodor(bool presence) => presence
        ? new AgentView("Hodor", "house:hodor", null) { Presence = [new PresenceView("working", "welding", Site, true, null, null)] }
        : new AgentView("Hodor", "house:hodor", Site);
}
