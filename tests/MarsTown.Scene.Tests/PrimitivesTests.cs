namespace MarsTown.Scene.Tests;

/// <summary>Primitives compare by value and serialize to stable text, so equal colonies give equal scenes (FR-014).</summary>
public class PrimitivesTests
{
    private static readonly Rgba Red = new(200, 40, 40);

    [Fact]
    public void Polygons_with_the_same_points_are_equal()
    {
        var a = new PolygonPrimitive("x", "building", "roof", [new(1, 2), new(3, 4), new(5, 6)], Fill.Solid, Red, Red, false);
        var b = new PolygonPrimitive("x", "building", "roof", [new(1, 2), new(3, 4), new(5, 6)], Fill.Solid, Red, Red, false);
        var c = new PolygonPrimitive("x", "building", "roof", [new(1, 2), new(3, 4), new(5, 7)], Fill.Solid, Red, Red, false);

        Assert.Equal(a, b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
        Assert.NotEqual(a, c);
    }

    [Fact]
    public void A_scene_serializes_one_line_per_primitive_in_order()
    {
        var scene = new Scene(
            1280,
            720,
            [
                new PolygonPrimitive("x", "building", "roof", [new(1, -2), new(3, 4), new(5, 6)], Fill.Outline, Red, new Rgba(1, 2, 3, 128), true),
                new LinePrimitive("x", "building", "floor_line", new(0, 0), new(10, -5), Red, false, true),
                new TextPrimitive("x", "building", "label", "001 Alpha", new(7, 8), 1, new Rgba(255, 255, 255)),
            ],
            null);

        Assert.Equal(
            "scene 1280x720\n"
            + "polygon x building roof outline #c82828ff #01020380 dashed 1,-2 3,4 5,6\n"
            + "line x building floor_line #c82828ff faint 0,0 10,-5\n"
            + "text x building label #ffffffff x1 7,8 001 Alpha\n",
            SceneText.Serialize(scene));
    }
}
