namespace MarsTown.Scene.Tests.Floyd;

public sealed class HoverDegeneratePolygonTests
{
    [Fact]
    public void Empty_polygon_is_not_hit()
    {
        var poly = new PolygonPrimitive("building:a", "building", "body", [], Fill.Solid, new Rgba(0, 0, 0), new Rgba(0, 0, 0), false);
        var scene = new Scene(100, 100, [poly], null);

        Assert.Null(Hover.ObjectAt(scene, new Point2(10, 10)));
    }

    [Fact]
    public void Single_vertex_polygon_is_not_hit()
    {
        var poly = new PolygonPrimitive("building:a", "building", "body", [new Point2(10, 10)], Fill.Solid, new Rgba(0, 0, 0), new Rgba(0, 0, 0), false);
        var scene = new Scene(100, 100, [poly], null);

        Assert.Null(Hover.ObjectAt(scene, new Point2(10, 10)));
    }

    [Fact]
    public void Two_vertex_polygon_is_not_hit_on_collinear_extension()
    {
        var poly = new PolygonPrimitive("building:a", "building", "body", [new Point2(0, 0), new Point2(10, 0)], Fill.Solid, new Rgba(0, 0, 0), new Rgba(0, 0, 0), false);
        var scene = new Scene(100, 100, [poly], null);

        Assert.Null(Hover.ObjectAt(scene, new Point2(50, 0)));
    }
}
