using static MarsTown.Scene.Tests.FeatureFixture;

namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>Spec 012 User Story 1 (T005): a flat blueprint and a low hologram before tasks exist (FR-001, FR-003).</summary>
public class Us1StagesTests
{
    private static readonly string[] Volumes = ["floor_solid", "floor_tentative", "floor_outline", "floor_placeholder", "floor_hologram", "roof", "floor_line"];

    [Fact]
    public void Sc1_a_blueprint_is_a_flat_dashed_overlay_on_the_ground_with_no_walls_roof_or_floors()
    {
        var scene = Build("blueprint", "Draft", 0, 0);

        var blueprint = Assert.Single(Polygons(scene, "blueprint"));
        Assert.Equal(Fill.Outline, blueprint.Fill);
        Assert.True(blueprint.Dashed);
        // 012 US6: the blueprint lies on the inset body, not the whole lot.
        Assert.Equal(Body(0), blueprint.Points.ToArray());
        Assert.DoesNotContain(Parts(scene), p => Volumes.Contains(p));
    }

    [Fact]
    public void Sc2_a_hologram_is_one_outline_floor_with_a_plain_edge_and_an_outline_top()
    {
        var scene = Build("hologram", "Draft", 0, 0);

        var parts = Polygons(scene, "floor_hologram");
        Assert.Equal(3, parts.Count);
        Assert.All(parts, p => Assert.Equal(Fill.Outline, p.Fill));
        Assert.All(parts, p => Assert.False(p.Dashed));
        Assert.Equal(SceneBuilder.PlaceholderFloors, FloorsOf(scene, "floor_hologram"));
        Assert.Empty(Polygons(scene, "blueprint"));
        Assert.DoesNotContain(Parts(scene), p => p is "floor_placeholder" or "roof" or "floor_outline" or "floor_line");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("annotated-hologram")]
    [InlineData("solid")]
    [InlineData("something-new")]
    public void Sc2_no_tasks_with_a_missing_or_other_stage_is_drawn_as_the_hologram(string? stage)
    {
        Assert.Equal(Signature(Build("hologram", "Draft", 0, 0)), Signature(Build(stage, "Draft", 0, 0)));
    }

    [Fact]
    public void A_blueprint_stage_is_matched_ignoring_case()
    {
        Assert.Single(Polygons(Build("Blueprint", "Draft", 0, 0), "blueprint"));
    }

    [Theory]
    [InlineData("blueprint")]
    [InlineData("hologram")]
    [InlineData("solid")]
    public void With_tasks_the_stage_is_ignored_and_the_floors_follow_the_counts(string stage)
    {
        var scene = Build(stage, "Draft", 0, 8);

        Assert.Equal(8, FloorsOf(scene, "floor_outline"));
        Assert.Empty(Polygons(scene, "floor_solid"));
        Assert.Empty(Polygons(scene, "blueprint"));
        Assert.Empty(Polygons(scene, "floor_hologram"));
    }

    [Fact]
    public void Sc7_the_stages_differ_from_one_another_with_colors_ignored()
    {
        var stages = new[]
        {
            Build("blueprint", "Draft", 0, 0),
            Build("hologram", "Draft", 0, 0),
            Build("annotated-hologram", "Draft", 0, 8),
            Build("solid", "Draft", 5, 5),
            Build("solid", "Draft", 10, 0),
        };

        var signatures = stages.Select(s => BodySignature(s)).ToList();

        Assert.Equal(stages.Length, signatures.Distinct().Count());
    }
}
