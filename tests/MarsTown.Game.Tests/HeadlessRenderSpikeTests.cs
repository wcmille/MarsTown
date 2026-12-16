using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace MarsTown.Game.Tests;

/// <summary>Research R1, task T001: a golden PNG can be rendered headless and is the same every time.</summary>
public class HeadlessRenderSpikeTests
{
    private static readonly Color Background = new(10, 10, 30);
    private static readonly Color TriangleColor = new(200, 40, 40);
    private static readonly Color TextColor = new(20, 200, 60);

    [Fact]
    public void Two_renders_give_identical_pngs_with_the_shapes_in_place()
    {
        var first = PngWriter.Encode(OffscreenRenderer.Render(256, 128, DrawSpike));
        var second = PngWriter.Encode(OffscreenRenderer.Render(256, 128, DrawSpike));
        Assert.True(OffscreenRenderer.LastWindowWasHidden, "the render window was shown");

        var image = PngTestReader.Decode(first);
        Assert.Equal((256, 128), (image.Width, image.Height));
        Assert.Equal(Rgba(Background), image.Pixel(5, 5));
        Assert.Equal(Rgba(TriangleColor), image.Pixel(70, 80));
        Assert.Equal(Rgba(TextColor), image.Pixel(190, 56));
        Assert.Equal(first, second);
    }

    private static (byte, byte, byte, byte) Rgba(Color c) => (c.R, c.G, c.B, c.A);

    private static void DrawSpike(GraphicsDevice device)
    {
        device.Clear(Background);
        device.RasterizerState = RasterizerState.CullNone;
        using var effect = new BasicEffect(device)
        {
            VertexColorEnabled = true,
            Projection = Matrix.CreateOrthographicOffCenter(0, 256, 128, 0, 0, 1),
        };
        VertexPositionColor[] vertices =
        [
            // The triangle, apex up.
            V(20, 100, TriangleColor), V(70, 20, TriangleColor), V(120, 100, TriangleColor),

            // One text rectangle (a bitmap-font pixel run), 150..230 x 50..62.
            V(150, 50, TextColor), V(230, 50, TextColor), V(230, 62, TextColor),
            V(150, 50, TextColor), V(230, 62, TextColor), V(150, 62, TextColor),
        ];
        foreach (var pass in effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            device.DrawUserPrimitives(PrimitiveType.TriangleList, vertices, 0, vertices.Length / 3);
        }
    }

    private static VertexPositionColor V(float x, float y, Color c) => new(new Vector3(x, y, 0), c);
}
