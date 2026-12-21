namespace MarsTown.Scene.Tests.Pins;

/// <summary>
/// Pins the point-in-polygon test behind the hover target (<see cref="Hover.ObjectAt"/>) before its copy in the game's
/// beacon controller is merged into it: inside or on the edge of a convex polygon in either winding, never for a
/// polygon of fewer than three points, and exact with coordinates whose products pass the range of an int.
/// </summary>
public class PolygonHitPinTests
{
    private static readonly Point2[] Clockwise = [new(10, 10), new(50, 10), new(50, 40), new(10, 40)];

    private static Scene With(IEnumerable<Point2> points) =>
        new(
            SceneBuilder.Width,
            SceneBuilder.Height,
            [new PolygonPrimitive("building:pin", "building", "body", [.. points], Fill.Solid, Palette.Lot, Palette.Edge, false)],
            null);

    [Theory]
    [InlineData(30, 25)]
    [InlineData(11, 39)]
    public void A_point_inside_a_clockwise_polygon_hits_it(int x, int y)
    {
        Assert.Equal("building:pin", Hover.ObjectAt(With(Clockwise), new Point2(x, y)));
    }

    [Fact]
    public void A_point_inside_a_counterclockwise_polygon_hits_it()
    {
        Assert.Equal("building:pin", Hover.ObjectAt(With(Clockwise.Reverse()), new Point2(30, 25)));
    }

    [Theory]
    [InlineData(10, 25)]
    [InlineData(50, 25)]
    [InlineData(30, 10)]
    [InlineData(30, 40)]
    [InlineData(10, 10)]
    [InlineData(50, 40)]
    public void A_point_on_an_edge_or_a_corner_hits_it(int x, int y)
    {
        Assert.Equal("building:pin", Hover.ObjectAt(With(Clockwise), new Point2(x, y)));
    }

    [Theory]
    [InlineData(9, 25)]
    [InlineData(51, 25)]
    [InlineData(30, 9)]
    [InlineData(30, 41)]
    [InlineData(0, 0)]
    public void A_point_outside_misses_it(int x, int y)
    {
        Assert.Null(Hover.ObjectAt(With(Clockwise), new Point2(x, y)));
    }

    [Fact]
    public void A_triangle_misses_a_point_beyond_its_slanted_edge()
    {
        Point2[] triangle = [new(0, 0), new(40, 0), new(0, 40)];

        Assert.Equal("building:pin", Hover.ObjectAt(With(triangle), new Point2(19, 20)));
        Assert.Equal("building:pin", Hover.ObjectAt(With(triangle), new Point2(20, 20)));
        Assert.Null(Hover.ObjectAt(With(triangle), new Point2(21, 20)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void A_polygon_of_fewer_than_three_points_never_hits(int count)
    {
        Point2[] points = [new(30, 25), new(31, 25)];

        Assert.Null(Hover.ObjectAt(With(points.Take(count)), new Point2(30, 25)));
    }

    [Fact]
    public void Coordinates_whose_products_pass_an_int_still_give_the_exact_answer()
    {
        Point2[] wide = [new(0, 0), new(100_000, 0), new(100_000, 100_000), new(0, 100_000)];

        Assert.Equal("building:pin", Hover.ObjectAt(With(wide), new Point2(99_999, 99_999)));
        Assert.Null(Hover.ObjectAt(With(wide), new Point2(100_001, 50_000)));
    }
}
