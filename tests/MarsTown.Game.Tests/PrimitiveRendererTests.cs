using MarsTown.Scene;

namespace MarsTown.Game.Tests;

/// <summary>Drawing details that the golden images rely on.</summary>
public class PrimitiveRendererTests
{
    private static readonly Rgba Black = new(0, 0, 0);
    private static readonly Rgba Amber = new(255, 207, 61);

    [Fact]
    public void A_hatched_polygon_draws_its_diagonal_lines_and_leaves_the_rest_unfilled()
    {
        var scene = new Scene.Scene(
            32,
            32,
            [
                new PolygonPrimitive("bg", "background", "background", [new(0, 0), new(32, 0), new(32, 32), new(0, 32)], Fill.Solid, Black, Black, false),
                new PolygonPrimitive("x", "building", "stale_mark", [new(0, 0), new(20, 0), new(20, 20), new(0, 20)], Fill.Hatch, Amber, Amber, false),
            ],
            null);

        var image = OffscreenRenderer.Render(32, 32, d => PrimitiveRenderer.Draw(d, scene));

        Assert.Equal((Amber.R, Amber.G, Amber.B, (byte)255), image.Pixel(3, 3));
        Assert.Equal((Amber.R, Amber.G, Amber.B, (byte)255), image.Pixel(9, 9));
        Assert.Equal((Black.R, Black.G, Black.B, (byte)255), image.Pixel(5, 3));
    }

    [Fact]
    public void The_camera_moves_the_map_but_not_the_background_or_the_ticker()
    {
        var scene = new Scene.Scene(
            SceneBuilder.Width,
            SceneBuilder.Height,
            [
                new PolygonPrimitive("bg", "background", "background", [new(0, 0), new(1280, 0), new(1280, 720), new(0, 720)], Fill.Solid, Black, Black, false),
                new PolygonPrimitive("b", "building", "roof", [new(0, 0), new(10, 0), new(10, 10), new(0, 10)], Fill.Solid, Amber, Amber, false),
                new PolygonPrimitive("ticker", "ticker", "ticker_strip", [new(0, 700), new(10, 700), new(10, 710), new(0, 710)], Fill.Solid, Amber, Amber, false),
            ],
            null);
        var camera = Camera.Default.Pan(Direction.Left);

        var image = OffscreenRenderer.Render(SceneBuilder.Width, SceneBuilder.Height, d => PrimitiveRenderer.Draw(d, scene, camera));

        Assert.Equal((Amber.R, Amber.G, Amber.B, (byte)255), image.Pixel(5 + Camera.PanStep, 5));
        Assert.Equal((Black.R, Black.G, Black.B, (byte)255), image.Pixel(5, 5));
        Assert.Equal((Amber.R, Amber.G, Amber.B, (byte)255), image.Pixel(5, 705));
    }
}
