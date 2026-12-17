using static MarsTown.Scene.Tests.FeatureFixture;

namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// Spec 012 User Story 1, FR-015 as amended 2026-12-16 ("Make an amendment to remove that micro-feature", T054): no task
/// tag is drawn on any building at any stage. This file replaces T007's assertions that tags T1 and T2 exist, on purpose.
/// </summary>
public class Us1TagsTests
{
    public static TheoryData<string, string, int, int, int?> Cases => new()
    {
        { "blueprint", "Draft", 0, 0, null },
        { "hologram", "Planned", 0, 0, null },
        { "annotated-hologram", "Draft", 0, 1, null },
        { "annotated-hologram", "Draft", 0, 2, null },
        { "annotated-hologram", "Planned", 0, 8, null },
        { "annotated-hologram", "Draft", 0, 40, null },
        { "solid", "Draft", 1, 7, null },
        { "solid", "Planned", 0, 8, 2 },
        { "solid", "Planned", 10, 0, null },
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void Sc3_no_stage_draws_a_task_tag(string stage, string status, int done, int remaining, int? tentative)
    {
        AssertNoTags(Build(stage, status, done, remaining, tentative));
    }

    [Fact]
    public void An_agent_inside_a_building_with_tasks_and_none_done_draws_no_tag()
    {
        AssertNoTags(Build("annotated-hologram", "Planned", 0, 8, null, new AgentView("Hodor", "house:hodor", "construction-site:001-a")));
    }

    [Fact]
    public void A_feature_named_like_a_tag_keeps_its_name_in_the_label_and_draws_no_tag()
    {
        var feature = Feature("annotated-hologram", "Draft", 0, 8) with { Name = "Tag fix T1" };
        var scene = SceneBuilder.Build(ColonyView.Empty with { Features = [feature] }, []);

        AssertNoTags(scene);
        Assert.Contains(scene.Labels.OfType<TextPrimitive>(), t => t.ObjectId == Id && t.Part == "label" && t.Text.Contains("T1", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("progress.json")]
    [InlineData("cutaway.json")]
    [InlineData("stages.json")]
    public void The_fixtures_with_tasks_and_none_done_draw_no_tag(string fixture)
    {
        AssertNoTags(SceneBuilder.Build(ColonyReader.Read(Fixture.Text(fixture))));
    }

    private static void AssertNoTags(Scene scene)
    {
        Assert.DoesNotContain(scene.Primitives, p => p.Part is "task_tag" or "task_tag_box");
        Assert.DoesNotContain(scene.Primitives.OfType<TextPrimitive>(), t => t.Kind == "building" && t.Text is "T1" or "T2");
    }
}
