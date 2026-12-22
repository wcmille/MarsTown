using MarsTown.Scene;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace MarsTown.Game;

/// <summary>
/// Draws a <see cref="Scene.Scene"/> with MonoGame, in the scene's order. Polygons are convex and filled as triangle fans;
/// lines are one pixel wide through pixel centers; text is the bitmap font's rectangles. A window keeps one renderer for
/// its device, so the effect, the sprite batch and the decoded sprites are made once; the static draws make a renderer
/// for one call.
/// </summary>
public sealed class PrimitiveRenderer : IDisposable
{
    private readonly GraphicsDevice device;
    private readonly BasicEffect effect;
    private readonly Batch batch;
    private readonly SpriteDrawer sprites;

    public PrimitiveRenderer(GraphicsDevice device)
    {
        ArgumentNullException.ThrowIfNull(device);
        this.device = device;
        effect = new BasicEffect(device) { VertexColorEnabled = true };
        batch = new Batch(device, effect);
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
                    AddPolygon(batch, p with { Points = [.. p.Points.Select(view.ToScreen)] });
                    break;
                case LinePrimitive l:
                    AddLine(batch, view.ToScreen(l.From), view.ToScreen(l.To), l.Faint ? l.Color with { A = (byte)(l.Color.A / 2) } : l.Color, l.Dashed);
                    break;
                case TextPrimitive t:
                    foreach (var r in BitmapFont.Rectangles(t.Text, t.Position, t.Scale))
                    {
                        Point2[] corners = [new(r.X, r.Y), new(r.X + r.Width, r.Y), new(r.X + r.Width, r.Y + r.Height), new(r.X, r.Y + r.Height)];
                        batch.Triangles([.. corners.Select(view.ToScreen)], t.Color);
                    }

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

    private static void AddPolygon(Batch batch, PolygonPrimitive p)
    {
        switch (p.Fill)
        {
            case Fill.Solid:
                batch.Triangles(p.Points, p.Color);
                break;
            case Fill.Outline:
                break;
            case Fill.Hatch:
                foreach (var (from, to) in Hatch.Lines(p.Points, Hatch.Spacing))
                {
                    batch.Line(from, to, p.Color);
                }

                break;
            default:
                throw new NotSupportedException($"fill {p.Fill} is not drawn");
        }

        for (var i = 0; i < p.Points.Count; i++)
        {
            AddLine(batch, p.Points[i], p.Points[(i + 1) % p.Points.Count], p.OutlineColor, p.Dashed);
        }
    }

    private static void AddLine(Batch batch, Point2 from, Point2 to, Rgba color, bool dashed)
    {
        if (!dashed)
        {
            batch.Line(from, to, color);
            return;
        }

        foreach (var (a, b) in Dashes.Segments(from, to))
        {
            batch.Line(a, b, color);
        }
    }

    /// <summary>Collects vertices and draws them in order, one call per run of triangles or lines.</summary>
    private sealed class Batch(GraphicsDevice device, BasicEffect effect)
    {
        private readonly List<VertexPositionColor> vertices = [];
        private PrimitiveType type = PrimitiveType.TriangleList;

        public void Triangles(IReadOnlyList<Point2> fan, Rgba color)
        {
            Switch(PrimitiveType.TriangleList);
            for (var i = 1; i + 1 < fan.Count; i++)
            {
                Add(fan[0].X, fan[0].Y, color);
                Add(fan[i].X, fan[i].Y, color);
                Add(fan[i + 1].X, fan[i + 1].Y, color);
            }
        }

        public void Line(Point2 from, Point2 to, Rgba color)
        {
            Switch(PrimitiveType.LineList);
            Add(from.X + 0.5f, from.Y + 0.5f, color);
            Add(to.X + 0.5f, to.Y + 0.5f, color);
        }

        public void Flush()
        {
            if (vertices.Count == 0)
            {
                return;
            }

            var items = vertices.ToArray();
            var count = type == PrimitiveType.TriangleList ? items.Length / 3 : items.Length / 2;
            foreach (var pass in effect.CurrentTechnique.Passes)
            {
                pass.Apply();
                device.DrawUserPrimitives(type, items, 0, count);
            }

            vertices.Clear();
        }

        private void Switch(PrimitiveType next)
        {
            if (next != type)
            {
                Flush();
                type = next;
            }
        }

        private void Add(float x, float y, Rgba c) =>
            vertices.Add(new VertexPositionColor(new Vector3(x, y, 0), new Color(c.R, c.G, c.B, c.A)));
    }
}
