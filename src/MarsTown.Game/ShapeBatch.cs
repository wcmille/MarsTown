using MarsTown.Scene;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace MarsTown.Game;

/// <summary>
/// Turns polygons, lines and text into colored vertices on the screen and hands them, in order, to the draw call: one
/// call per run of triangles or lines, with the vertices and the count of primitives. The vertex array and the screen
/// points are kept and reused, so the array handed over may be longer than the run. Polygons are convex and filled as
/// triangle fans; lines are one pixel wide through pixel centers; text is the bitmap font's rectangles.
/// </summary>
public sealed class ShapeBatch(Action<PrimitiveType, VertexPositionColor[], int> draw)
{
    private readonly List<Point2> screen = [];
    private VertexPositionColor[] vertices = new VertexPositionColor[256];
    private int count;
    private PrimitiveType type = PrimitiveType.TriangleList;

    public void Polygon(PolygonPrimitive polygon, Camera view)
    {
        ArgumentNullException.ThrowIfNull(polygon);
        ArgumentNullException.ThrowIfNull(view);
        screen.Clear();
        for (var i = 0; i < polygon.Points.Count; i++)
        {
            screen.Add(view.ToScreen(polygon.Points[i]));
        }

        switch (polygon.Fill)
        {
            case Fill.Solid:
                Triangles(screen, polygon.Color);
                break;
            case Fill.Outline:
                break;
            case Fill.Hatch:
                foreach (var (from, to) in Hatch.Lines(screen, Hatch.Spacing))
                {
                    Line(from, to, polygon.Color);
                }

                break;
            default:
                throw new NotSupportedException($"fill {polygon.Fill} is not drawn");
        }

        for (var i = 0; i < screen.Count; i++)
        {
            Line(screen[i], screen[(i + 1) % screen.Count], polygon.OutlineColor, polygon.Dashed);
        }
    }

    public void Line(LinePrimitive line, Camera view)
    {
        ArgumentNullException.ThrowIfNull(line);
        ArgumentNullException.ThrowIfNull(view);
        Line(view.ToScreen(line.From), view.ToScreen(line.To), line.Faint ? line.Color with { A = (byte)(line.Color.A / 2) } : line.Color, line.Dashed);
    }

    public void Text(TextPrimitive text, Camera view)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(view);
        foreach (var r in BitmapFont.Rectangles(text.Text, text.Position, text.Scale))
        {
            Rectangle(view.ToScreen(new(r.X, r.Y)), view.ToScreen(new(r.X + r.Width, r.Y)), view.ToScreen(new(r.X + r.Width, r.Y + r.Height)), view.ToScreen(new(r.X, r.Y + r.Height)), text.Color);
        }
    }

    /// <summary>Hands the collected vertices to the draw call.</summary>
    public void Flush()
    {
        if (count == 0)
        {
            return;
        }

        draw(type, vertices, type == PrimitiveType.TriangleList ? count / 3 : count / 2);
        count = 0;
    }

    private void Line(Point2 from, Point2 to, Rgba color, bool dashed)
    {
        if (!dashed)
        {
            Line(from, to, color);
            return;
        }

        foreach (var (a, b) in Dashes.Segments(from, to))
        {
            Line(a, b, color);
        }
    }

    private void Triangles(IReadOnlyList<Point2> fan, Rgba color)
    {
        Switch(PrimitiveType.TriangleList);
        for (var i = 1; i + 1 < fan.Count; i++)
        {
            Add(fan[0].X, fan[0].Y, color);
            Add(fan[i].X, fan[i].Y, color);
            Add(fan[i + 1].X, fan[i + 1].Y, color);
        }
    }

    /// <summary>A rectangle by its corners, clockwise from the top left: the fan of <see cref="Triangles"/> over them.</summary>
    private void Rectangle(Point2 a, Point2 b, Point2 c, Point2 d, Rgba color)
    {
        Switch(PrimitiveType.TriangleList);
        Add(a.X, a.Y, color);
        Add(b.X, b.Y, color);
        Add(c.X, c.Y, color);
        Add(a.X, a.Y, color);
        Add(c.X, c.Y, color);
        Add(d.X, d.Y, color);
    }

    private void Line(Point2 from, Point2 to, Rgba color)
    {
        Switch(PrimitiveType.LineList);
        Add(from.X + 0.5f, from.Y + 0.5f, color);
        Add(to.X + 0.5f, to.Y + 0.5f, color);
    }

    private void Switch(PrimitiveType next)
    {
        if (next != type)
        {
            Flush();
            type = next;
        }
    }

    private void Add(float x, float y, Rgba c)
    {
        if (count == vertices.Length)
        {
            Array.Resize(ref vertices, vertices.Length * 2);
        }

        vertices[count++] = new VertexPositionColor(new Vector3(x, y, 0), new Color(c.R, c.G, c.B, c.A));
    }
}
