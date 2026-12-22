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
    public void Focusing_the_same_beacon_twice_gives_the_same_scene()
    {
        var gray = new Rgba(90, 90, 90);
        var shape = new PolygonPrimitive("beacon:question", "beacon", "beacon", HoverAllocationTests.Square(10, 20, 28), Fill.Solid, gray, gray, false);
        var farm = HoverAllocationTests.Farm(50);
        var scene = farm with { Primitives = [.. farm.Primitives, shape] };

        var first = Beacons.WithFocus(scene, "question");
        var second = Beacons.WithFocus(scene, "question");

        Assert.Same(first, second);
        var ring = Assert.IsType<PolygonPrimitive>(first.Primitives[^1]);
        Assert.Equal([new(5, 15), new(43, 15), new(43, 53), new(5, 53)], ring.Points);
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
