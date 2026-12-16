using static MarsTown.Scene.Tests.FeatureFixture;

namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>Spec 012 User Story 1 (T006): a finished building has lit windows and a roof flag (FR-014).</summary>
public class Us1FinishedTests
{
    [Fact]
    public void Sc4_all_tasks_done_draws_a_roof_flag_and_windows_on_both_walls_and_no_outline()
    {
        var scene = Build("solid", "Built", 10, 0);
        var roof = Diamond(10 * SceneBuilder.FloorHeight);
        var (roofTop, roofBottom) = (roof[0].Y, roof[2].Y);

        var pole = Assert.Single(Lines(scene, "roof_flag_pole"));
        Assert.InRange(pole.From.Y, roofTop, roofBottom);
        Assert.True(pole.To.Y < pole.From.Y, "the pole points up");
        var flag = Assert.Single(Polygons(scene, "roof_flag"));
        Assert.Equal(Fill.Solid, flag.Fill);
        Assert.All(flag.Points, p => Assert.True(p.Y < roofBottom));

        var windows = Polygons(scene, "window");
        Assert.Equal(4, windows.Count);
        var bottom = roof[2].X;
        Assert.Equal(2, windows.Count(w => w.Points.All(p => p.X <= bottom)));
        Assert.Equal(2, windows.Count(w => w.Points.All(p => p.X >= bottom)));
        Assert.All(windows, w => Assert.Equal(Fill.Solid, w.Fill));
        Assert.Empty(Polygons(scene, "floor_outline"));
    }

    [Theory]
    [InlineData(9, 1, null)]
    [InlineData(4, 6, 10)]
    [InlineData(0, 0, null)]
    [InlineData(0, 5, null)]
    public void Sc5_a_building_with_tasks_left_or_without_tasks_has_no_flag_and_no_windows(int done, int remaining, int? tentative)
    {
        var scene = Build("solid", "Built", done, remaining, tentative);

        Assert.DoesNotContain(Parts(scene), p => p is "roof_flag" or "roof_flag_pole" or "window");
    }

    [Fact]
    public void Sc6_the_flag_and_windows_appear_in_the_draw_after_the_last_task_is_done()
    {
        var before = Build("solid", "Built", 9, 1);
        var after = Build("solid", "Built", 10, 0);

        Assert.DoesNotContain("roof_flag", Parts(before));
        Assert.Contains("roof_flag", Parts(after));
        Assert.NotEqual(BodySignature(before), BodySignature(after));
    }

    [Fact]
    public void A_short_finished_building_keeps_its_windows_inside_its_walls()
    {
        var scene = Build("solid", "Built", 1, 0);
        var ground = Diamond(0)[2].Y;
        var roofEdge = Diamond(SceneBuilder.FloorHeight)[3].Y;

        Assert.Equal(4, Polygons(scene, "window").Count);
        Assert.All(Polygons(scene, "window").SelectMany(w => w.Points), p => Assert.InRange(p.Y, roofEdge, ground));
    }
}
