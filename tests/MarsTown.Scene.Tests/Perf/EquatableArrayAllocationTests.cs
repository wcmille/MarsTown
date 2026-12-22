namespace MarsTown.Scene.Tests.Perf;

/// <summary>Walking an <see cref="EquatableArray{T}"/> runs per polygon per frame, so it must not allocate.</summary>
public sealed class EquatableArrayAllocationTests
{
    [Fact]
    public void Foreach_over_points_allocates_nothing()
    {
        EquatableArray<Point2> points = [new(1, 2), new(3, 4), new(5, 6)];
        var sum = 0;

        var bytes = Allocations.Of(() =>
        {
            foreach (var p in points)
            {
                sum += p.X;
            }
        });

        Assert.Equal(0, bytes);
        Assert.Equal(18, sum);
    }
}
