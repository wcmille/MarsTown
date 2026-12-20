namespace MarsTown.Scene.Tests.Floyd;

public sealed class BuildingNegativeTasksTests
{
    [Fact]
    public void Negative_tasks_done_with_negative_tentative_done_clamps_to_zero_without_corrupting_floors_or_label()
    {
        var negative = new FeatureView("001-feat", 1, "feat", "Planned", true, "planned", -2, 5, false, 0.0)
        {
            TasksTentativeDone = -1,
        };
        var zero = new FeatureView("001-feat", 1, "feat", "Planned", true, "planned", 0, 5, false, 0.0);

        Assert.Equal("001 feat · 5 tasks", SceneBuilder.FullLabel(negative));

        var negativeWalls = SceneBuilder.Build(new ColonyView(1, [negative], [], [], [], null)).Primitives
            .OfType<PolygonPrimitive>()
            .Where(p => p.ObjectId == "building:001-feat" && p.Part == "floor_outline")
            .SelectMany(p => p.Points)
            .ToList();
        var zeroWalls = SceneBuilder.Build(new ColonyView(1, [zero], [], [], [], null)).Primitives
            .OfType<PolygonPrimitive>()
            .Where(p => p.ObjectId == "building:001-feat" && p.Part == "floor_outline")
            .SelectMany(p => p.Points)
            .ToList();

        Assert.Equal(zeroWalls, negativeWalls);
    }
}
