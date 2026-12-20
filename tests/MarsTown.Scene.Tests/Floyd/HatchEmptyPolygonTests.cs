namespace MarsTown.Scene.Tests.Floyd;

public sealed class HatchEmptyPolygonTests
{
    [Fact]
    public void Empty_polygon_returns_no_hatch_lines()
    {
        Assert.Empty(Hatch.Lines([], 5));
    }

    [Fact]
    public void Degenerate_polygon_with_fewer_than_three_vertices_returns_no_hatch_lines()
    {
        Assert.Empty(Hatch.Lines([new Point2(0, 0), new Point2(10, 10)], 5));
    }
}
