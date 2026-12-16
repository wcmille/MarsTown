using static MarsTown.Scene.Tests.FeatureFixture;

namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>Spec 012 User Story 2 (T002): at least one solid floor above 30 tasks, at most 29 until all are done (FR-002, SC-002).</summary>
public class Us2FloorRuleTests
{
    [Theory]
    [InlineData(1, 39, 1, 29)]
    [InlineData(1, 399, 1, 29)]
    [InlineData(39, 1, 29, 1)]
    [InlineData(40, 0, 30, 0)]
    [InlineData(10, 30, 7, 23)]
    public void Above_thirty_tasks_a_done_task_gives_at_least_one_solid_floor_and_at_most_29_until_all_are_done(int done, int remaining, int solid, int outline)
    {
        var scene = Build("solid", "Draft", done, remaining);

        Assert.Equal(solid, FloorsOf(scene, "floor_solid"));
        Assert.Equal(outline, FloorsOf(scene, "floor_outline"));
    }

    [Fact]
    public void Exactly_thirty_tasks_give_thirty_floors_one_per_task()
    {
        var scene = Build("solid", "Draft", 13, 17);

        Assert.Equal(13, FloorsOf(scene, "floor_solid"));
        Assert.Equal(17, FloorsOf(scene, "floor_outline"));
        Assert.Equal(2 * 29, Lines(scene, "floor_line").Count);
    }

    [Fact]
    public void Above_thirty_tasks_a_reported_task_beyond_the_merged_ones_shows_at_least_one_tentative_floor()
    {
        var scene = Build("solid", "Draft", 40, 360, tentative: 41);

        Assert.Equal(3, FloorsOf(scene, "floor_solid"));
        Assert.Equal(1, FloorsOf(scene, "floor_tentative"));
        Assert.Equal(26, FloorsOf(scene, "floor_outline"));
    }

    [Fact]
    public void Above_thirty_tasks_with_one_task_left_the_reported_floors_never_fill_the_building()
    {
        var scene = Build("solid", "Draft", 398, 2, tentative: 399);

        Assert.Equal(29, FloorsOf(scene, "floor_solid"));
        Assert.Equal(0, FloorsOf(scene, "floor_tentative"));
        Assert.Equal(1, FloorsOf(scene, "floor_outline"));
    }
}
