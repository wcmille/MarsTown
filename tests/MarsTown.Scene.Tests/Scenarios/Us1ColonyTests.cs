namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>Spec 004 User Story 1: see the colony of my project (FR-001, FR-002, FR-005, FR-006, FR-014).</summary>
public class Us1ColonyTests
{
    [Fact]
    public void Sc1_three_specs_without_tasks_give_three_labeled_buildings_at_placeholder_height_and_the_data_core()
    {
        var scene = SceneBuilder.Build(ColonyReader.Read(Fixture.Text("three-specs.json")));

        Assert.Equal(["building:001-alpha", "building:002-beta", "building:003-gamma"], ObjectIds(scene, "building"));
        Assert.Equal(["001 Alpha", "002 Beta", "003 Gamma"], Labels(scene, "building"));
        for (var i = 0; i < 3; i++)
        {
            // Spec 012 (T009): a Draft blueprint is flat, so its blueprint overlay lies on the ground in place of a roof at placeholder height.
            var tile = Layout.BuildingTile(i);
            var blueprint = Part(scene, ObjectIds(scene, "building")[i], "blueprint");
            // 012 US6: the blueprint is the inset body on its lot.
            Assert.Equal(Layout.BuildingBody(tile)[0].Y, blueprint.Points.Min(p => p.Y));
        }

        Assert.Equal(["data-core"], ObjectIds(scene, "data-core"));
        Assert.Equal(["Watney · data core"], Labels(scene, "data-core"));
    }

    [Fact]
    public void Sc2_agents_named_in_definition_files_get_one_labeled_house_each_and_Watney_none()
    {
        var scene = SceneBuilder.Build(ColonyReader.Read(Fixture.Text("agents.json")));

        Assert.Equal(["house:hodor", "house:floyd", "house:carol"], ObjectIds(scene, "house"));
        Assert.Equal(["Hodor", "Floyd", "Carol"], Labels(scene, "house"));
    }

    [Fact]
    public void Sc2_a_Watney_entry_with_a_house_is_ignored_by_the_scene_too()
    {
        var view = ColonyView.Empty with { Agents = [new AgentView("Watney", "house:watney", null), new AgentView("Hodor", "house:hodor", null)] };

        Assert.Equal(["house:hodor"], ObjectIds(SceneBuilder.Build(view), "house"));
    }

    [Fact]
    public void An_agent_without_a_house_gets_no_house()
    {
        var view = ColonyView.Empty with { Agents = [new AgentView("Belle", null, null)] };

        Assert.Empty(ObjectIds(SceneBuilder.Build(view), "house"));
    }

    [Fact]
    public void Sc3_the_same_colony_json_builds_equal_scenes_and_equal_serializations()
    {
        var json = Fixture.Text("three-specs.json");

        var first = SceneBuilder.Build(ColonyReader.Read(json));
        var second = SceneBuilder.Build(ColonyReader.Read(json));

        Assert.Equal(first, second);
        Assert.Equal(SceneText.Serialize(first), SceneText.Serialize(second));
        Assert.NotEmpty(first.Primitives);
    }

    [Fact]
    public void The_data_core_is_on_the_map_for_an_empty_colony_too()
    {
        var scene = SceneBuilder.Build(ColonyView.Empty);

        Assert.Equal(["data-core"], ObjectIds(scene, "data-core"));
        Assert.Equal((1280, 720), (scene.Width, scene.Height));
    }

    [Fact]
    public void Repeated_labels_are_told_apart_by_number()
    {
        var view = ColonyView.Empty with { Agents = [new AgentView("Hodor", "house:a", null), new AgentView("Hodor", "house:b", null)] };

        Assert.Equal(["Hodor", "Hodor (2)"], Labels(SceneBuilder.Build(view), "house"));
    }

    [Fact]
    public void A_long_feature_name_is_shown_in_full_on_its_hover_label()
    {
        var feature = new FeatureView("004-map-ui-shell", 4, "Map, UI Shell and Watney's Data Core", "Draft", true, "solid", 0, 0, true, 0);
        var view = ColonyView.Empty with { Features = [feature] };

        var label = Assert.Single(Labels(SceneBuilder.Build(view), "building"));
        Assert.Equal("004 Map, UI Shell and Watney's Data Core", label);
    }

    [Fact]
    public void Labels_are_drawn_after_every_body_so_they_stay_on_top()
    {
        var scene = SceneBuilder.Build(ColonyReader.Read(Fixture.Text("contract-example.json")));
        var parts = scene.WithHover(scene.Labels[0].ObjectId).Primitives.Select(p => p.Part).ToList();

        Assert.True(parts.LastIndexOf("roof") < parts.IndexOf("label_box"), "a roof is drawn after a label");
    }

    internal static List<string> ObjectIds(Scene scene, string kind) =>
        scene.Primitives.Where(p => p.Kind == kind).Select(p => p.ObjectId).Distinct().ToList();

    /// <summary>The hover labels of every object of <paramref name="kind"/>; asserts none is drawn at rest (FR-020).</summary>
    internal static List<string> Labels(Scene scene, string kind)
    {
        Assert.DoesNotContain(scene.Primitives, p => p.Kind == kind && p.Part is "label" or "label_box");
        return [.. scene.Labels.OfType<TextPrimitive>().Where(t => t.Kind == kind && t.Part == "label").Select(t => t.Text)];
    }

    internal static PolygonPrimitive Part(Scene scene, string objectId, string part) =>
        scene.Primitives.OfType<PolygonPrimitive>().Single(p => p.ObjectId == objectId && p.Part == part);
}
