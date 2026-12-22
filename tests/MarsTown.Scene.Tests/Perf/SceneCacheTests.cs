namespace MarsTown.Scene.Tests.Perf;

/// <summary>The hovered scene and the board's bounds are read on every frame, drag step and key press: worked out once per scene.</summary>
public sealed class SceneCacheTests
{
    [Fact]
    public void Hovering_the_same_object_twice_gives_the_same_scene()
    {
        var scene = HoverAllocationTests.Farm(50);

        var first = scene.WithHover("farm:plot7");
        var second = scene.WithHover("farm:plot7");

        Assert.Same(first, second);
        Assert.Equal([.. scene.Primitives, scene.Labels[7]], first.Primitives);
    }

    [Fact]
    public void Hovering_another_object_gives_its_own_scene()
    {
        var scene = HoverAllocationTests.Farm(50);

        _ = scene.WithHover("farm:plot7");
        var other = scene.WithHover("farm:plot8");

        Assert.Equal([.. scene.Primitives, scene.Labels[8]], other.Primitives);
    }

    [Fact]
    public void The_board_bounds_are_worked_out_once()
    {
        var scene = HoverAllocationTests.Farm(2000);
        Bounds? bounds = null;

        var bytes = Allocations.Of(() => bounds = scene.BoardBounds);

        Assert.Equal(0, bytes);
        Assert.Equal(new Bounds(4000, 4000, 6000, 6000), bounds);
    }
}
