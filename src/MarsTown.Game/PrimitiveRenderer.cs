using MarsTown.Scene;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace MarsTown.Game;

/// <summary>
/// Draws a <see cref="Scene.Scene"/> with MonoGame, in the scene's order: shapes through the <see cref="ShapeBatch"/>,
/// sprites through the sprite drawer. A window keeps one renderer for
/// its device, so the effect, the sprite batch and the decoded sprites are made once; the static draws make a renderer
/// for one call.
/// </summary>
public sealed class PrimitiveRenderer : IDisposable
{
    private readonly GraphicsDevice device;
    private readonly BasicEffect effect;
    private readonly ShapeBatch batch;
    private readonly SpriteDrawer sprites;

    public PrimitiveRenderer(GraphicsDevice device)
    {
        ArgumentNullException.ThrowIfNull(device);
        this.device = device;
        effect = new BasicEffect(device) { VertexColorEnabled = true };
        batch = new ShapeBatch(DrawVertices);
        sprites = new SpriteDrawer(device);
    }

    public static void Draw(GraphicsDevice device, Scene.Scene scene) => Draw(device, scene, Camera.Default);

    /// <summary>Draws the scene once with a renderer made for this call.</summary>
    public static void Draw(GraphicsDevice device, Scene.Scene scene, Camera camera)
    {
        using var renderer = new PrimitiveRenderer(device);
        renderer.Draw(scene, camera);
    }

    public void Dispose()
    {
        sprites.Dispose();
        effect.Dispose();
    }

    /// <summary>Draws the scene through the camera; the background, banner, ticker, tooltip, project menu and rotate buttons stay fixed on the screen.</summary>
    public void Draw(Scene.Scene scene, Camera camera)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(camera);
        device.RasterizerState = RasterizerState.CullNone;
        device.BlendState = BlendState.NonPremultiplied;
        device.DepthStencilState = DepthStencilState.None;
        effect.Projection = Matrix.CreateOrthographicOffCenter(0, scene.Width, scene.Height, 0, 0, 1);
        foreach (var primitive in scene.Primitives)
        {
            var view = primitive.Kind is "background" or "banner" or "ticker" or "tooltip" or Scene.Menu.MenuLayout.Kind or RotateButtons.Kind ? Camera.Default : camera;
            switch (primitive)
            {
                case PolygonPrimitive p:
                    batch.Polygon(p, view);
                    break;
                case LinePrimitive l:
                    batch.Line(l, view);
                    break;
                case TextPrimitive t:
                    batch.Text(t, view);
                    break;
                case SpritePrimitive s:
                    batch.Flush();
                    sprites.Draw(s, view);
                    break;
                default:
                    throw new NotSupportedException($"cannot draw {primitive.GetType().Name}");
            }
        }

        batch.Flush();
    }

    private void DrawVertices(PrimitiveType type, VertexPositionColor[] vertices, int count)
    {
        foreach (var pass in effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            device.DrawUserPrimitives(type, vertices, 0, count);
        }
    }
}
