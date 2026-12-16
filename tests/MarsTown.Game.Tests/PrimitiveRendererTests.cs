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
}
