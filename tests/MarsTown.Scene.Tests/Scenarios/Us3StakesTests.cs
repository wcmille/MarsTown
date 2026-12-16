using static MarsTown.Scene.Tests.FeatureFixture;

namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>
/// Spec 012 User Story 3 (T012): survey stakes show a spec cleared for construction (Planned or In progress, DECIDED
/// 2026-12-16) until its last task is done; the picture follows the status line as given (FR-006, FR-007, SC-004).
/// </summary>
public class Us3StakesTests
{
    public static TheoryData<string?, int, int> Stages => new()
    {
        { "blueprint", 0, 0 },
        { "hologram", 0, 0 },
        { "annotated-hologram", 0, 8 },
        { "solid", 5, 5 },
        { "solid", 10, 30 },
    };

    [Theory]
    [MemberData(nameof(Stages))]
    public void Sc1_a_Draft_spec_has_no_stakes_at_any_stage(string? stage, int done, int remaining)
    {
        var scene = Build(stage, "Draft", done, remaining);

        Assert.DoesNotContain(Parts(scene), p => p is "stake" or "stake_flag" or "blueprint_grid");
    }

    [Fact]
    public void Sc2_a_Planned_blueprint_has_a_grid_and_a_stake_with_a_flag_at_each_corner()
    {
        var scene = Build("blueprint", "Planned", 0, 0);

        AssertStakesAtTheCorners(scene);
        var grid = Lines(scene, "blueprint_grid");
        Assert.Equal(4, grid.Count);
        var footprint = Diamond(0);
        Assert.All(grid.SelectMany(l => new[] { l.From, l.To }), p =>
        {
            Assert.InRange(p.X, footprint[3].X, footprint[1].X);
            Assert.InRange(p.Y, footprint[0].Y, footprint[2].Y);
        });
    }

    [Theory]
    [MemberData(nameof(Stages))]
    public void Sc3_a_Planned_spec_keeps_its_stakes_at_every_stage_until_the_last_task_is_done(string? stage, int done, int remaining)
    {
        AssertStakesAtTheCorners(Build(stage, "Planned", done, remaining));
    }

    [Fact]
    public void Sc3_the_grid_is_only_on_the_flat_blueprint()
    {
        Assert.Empty(Lines(Build("hologram", "Planned", 0, 0), "blueprint_grid"));
        Assert.Empty(Lines(Build("solid", "Planned", 2, 3), "blueprint_grid"));
    }

    [Fact]
    public void Sc4_a_Planned_spec_with_its_last_task_done_has_the_roof_flag_and_no_stakes()
    {
        var scene = Build("solid", "Planned", 10, 0);

        Assert.DoesNotContain(Parts(scene), p => p is "stake" or "stake_flag");
        Assert.Contains("roof_flag", Parts(scene));
    }

    [Theory]
    [InlineData("In progress", true)]
    [InlineData("planned", true)]
    [InlineData("PLANNED", true)]
    [InlineData("in progress", true)]
    [InlineData("Built", false)]
    [InlineData("Done", false)]
    [InlineData("Draft", false)]
    [InlineData("Approved", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Sc6_stakes_follow_the_status_line_as_given_ignoring_case(string? status, bool staked)
    {
        var scene = Build("solid", status, 2, 3);

        Assert.Equal(staked ? 4 : 0, Lines(scene, "stake").Count);
    }

    [Fact]
    public void Sc5_the_scene_draws_the_status_it_is_given_and_status_synced_changes_the_stale_mark_not_the_stakes()
    {
        var synced = SceneBuilder.Build(One("solid", "Planned", 2, 3), []);
        var unsynced = SceneBuilder.Build(ColonyView.Empty with { Features = [Feature("solid", "Planned", 2, 3) with { StatusSynced = false }] }, []);

        Assert.Equal(Lines(synced, "stake"), Lines(unsynced, "stake"));
        Assert.Equal(Polygons(synced, "stake_flag"), Polygons(unsynced, "stake_flag"));
        Assert.Contains("stale_mark", Parts(unsynced));
        Assert.DoesNotContain("stale_mark", Parts(synced));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(1, 0)]
    [InlineData(29, 1)]
    [InlineData(40, 0)]
    public void Stakes_and_the_roof_flag_never_show_together(int done, int remaining)
    {
        var parts = Parts(Build("solid", "Planned", done, remaining));

        Assert.False(parts.Contains("stake") && parts.Contains("roof_flag"));
        Assert.True(parts.Contains("stake") || parts.Contains("roof_flag"));
    }

    [Theory]
    [MemberData(nameof(Stages))]
    public void A_Planned_and_a_Draft_building_differ_with_colors_ignored(string? stage, int done, int remaining)
    {
        Assert.NotEqual(BodySignature(Build(stage, "Draft", done, remaining)), BodySignature(Build(stage, "Planned", done, remaining)));
    }

    [Fact]
    public void Sc7_the_six_pictures_of_stages_png_differ_from_one_another_with_colors_ignored()
    {
        var stages = new[]
        {
            Build("blueprint", "Draft", 0, 0),
            Build("blueprint", "Planned", 0, 0),
            Build("hologram", "Planned", 0, 0),
            Build("annotated-hologram", "Planned", 0, 8),
            Build("solid", "Planned", 5, 5),
            Build("solid", "Planned", 10, 0),
        };

        Assert.Equal(stages.Length, stages.Select(s => BodySignature(s)).Distinct().Count());
    }

    private static void AssertStakesAtTheCorners(Scene scene)
    {
        var stakes = Lines(scene, "stake");
        Assert.Equal(4, stakes.Count);
        Assert.Equal(Diamond(0).OrderBy(p => p.X).ThenBy(p => p.Y), stakes.Select(s => s.From).OrderBy(p => p.X).ThenBy(p => p.Y));
        Assert.All(stakes, s => Assert.True(s.To.Y < s.From.Y, "a stake points up"));
        var flags = Polygons(scene, "stake_flag");
        Assert.Equal(4, flags.Count);
        Assert.All(flags, f => Assert.Contains(stakes, s => f.Points.Contains(s.To)));
    }
}
