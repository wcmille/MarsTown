using System.Text.Json.Nodes;
using MarsTown.Game.Desk;
using MarsTown.Scene;

namespace MarsTown.Game.Tests.Desk;

/// <summary>
/// Pins the point-in-polygon test of the beacon controller (a click on the colony center opens the list panel, 006 D5)
/// before it is merged with the hover's copy: inside or on the edge of a convex polygon in either winding, never for a
/// polygon of fewer than three points, and exact with coordinates whose products pass the range of an int.
/// </summary>
public sealed class ColonyCenterHitPinTests
{
    private static readonly Point2[] Clockwise = [new(10, 10), new(50, 10), new(50, 40), new(10, 40)];

    private static bool Opens(IEnumerable<Point2> center, Point2 click)
    {
        var map = new Scene.Scene(
            SceneBuilder.Width,
            SceneBuilder.Height,
            [new PolygonPrimitive("colony-center", "colony-center", "plaza", [.. center], Fill.Solid, Palette.Plaza, Palette.Edge, false)],
            null);
        var controller = new BeaconController(() => new JsonObject(), actions: null);
        controller.Click(map, Camera.Default, click, SceneSize.Default);
        return controller.IsOpen;
    }

    [Theory]
    [InlineData(30, 25)]
    [InlineData(11, 39)]
    public void A_click_inside_a_clockwise_center_opens_the_panel(int x, int y)
    {
        Assert.True(Opens(Clockwise, new Point2(x, y)));
    }

    [Fact]
    public void A_click_inside_a_counterclockwise_center_opens_the_panel()
    {
        Assert.True(Opens(Clockwise.Reverse(), new Point2(30, 25)));
    }

    [Theory]
    [InlineData(10, 25)]
    [InlineData(50, 25)]
    [InlineData(30, 10)]
    [InlineData(30, 40)]
    [InlineData(10, 10)]
    [InlineData(50, 40)]
    public void A_click_on_an_edge_or_a_corner_opens_the_panel(int x, int y)
    {
        Assert.True(Opens(Clockwise, new Point2(x, y)));
    }

    [Theory]
    [InlineData(9, 25)]
    [InlineData(51, 25)]
    [InlineData(30, 9)]
    [InlineData(30, 41)]
    [InlineData(0, 0)]
    public void A_click_outside_leaves_the_panel_closed(int x, int y)
    {
        Assert.False(Opens(Clockwise, new Point2(x, y)));
    }

    [Fact]
    public void A_triangular_center_misses_a_click_beyond_its_slanted_edge()
    {
        Point2[] triangle = [new(0, 0), new(40, 0), new(0, 40)];

        Assert.True(Opens(triangle, new Point2(19, 20)));
        Assert.True(Opens(triangle, new Point2(20, 20)));
        Assert.False(Opens(triangle, new Point2(21, 20)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void A_center_of_fewer_than_three_points_never_opens_the_panel(int count)
    {
        Point2[] points = [new(30, 25), new(31, 25)];

        Assert.False(Opens(points.Take(count), new Point2(30, 25)));
    }

    [Fact]
    public void Coordinates_whose_products_pass_an_int_still_give_the_exact_answer()
    {
        Point2[] wide = [new(0, 0), new(100_000, 0), new(100_000, 100_000), new(0, 100_000)];

        Assert.True(Opens(wide, new Point2(99_999, 99_999)));
        Assert.False(Opens(wide, new Point2(100_001, 50_000)));
    }
}
