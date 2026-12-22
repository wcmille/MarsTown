using MarsTown.Scene;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace MarsTown.Game;

/// <summary>
/// Turns polygons, lines and text into colored vertices on the screen and hands them, in order, to the draw call: one
/// call per run of triangles or lines, with the vertices and the count of primitives. Polygons are convex and filled as
/// triangle fans; lines are one pixel wide through pixel centers; text is the bitmap font's rectangles.
/// </summary>
public sealed class ShapeBatch(Action<PrimitiveType, VertexPositionColor[], int> draw)
{
    private readonly List<VertexPositionColor> vertices = [];
    private PrimitiveType type = PrimitiveType.TriangleList;

    public void Polygon(PolygonPrimitive polygon, Camera view)
    {
        ArgumentNullException.ThrowIfNull(polygon);
        ArgumentNullException.ThrowIfNull(view);
        var p = polygon with { Points = [.. polygon.Points.Select(view.ToScreen)] };
        switch (p.Fill)
        {
            case Fill.Solid:
                Triangles(p.Points, p.Color);
                break;
            case Fill.Outline:
                break;
            case Fill.Hatch:
                foreach (var (from, to) in Hatch.Lines(p.Points, Hatch.Spacing))
                {
                    Line(from, to, p.Color);
                }

                break;
            default:
                throw new NotSupportedException($"fill {p.Fill} is not drawn");
        }

        for (var i = 0; i < p.Points.Count; i++)
        {
            Line(p.Points[i], p.Points[(i + 1) % p.Points.Count], p.OutlineColor, p.Dashed);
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
            Point2[] corners = [new(r.X, r.Y), new(r.X + r.Width, r.Y), new(r.X + r.Width, r.Y + r.Height), new(r.X, r.Y + r.Height)];
            Triangles([.. corners.Select(view.ToScreen)], text.Color);
        }
    }

    /// <summary>Hands the collected vertices to the draw call.</summary>
    public void Flush()
    {
        if (vertices.Count == 0)
        {
            return;
        }

        var items = vertices.ToArray();
        draw(type, items, type == PrimitiveType.TriangleList ? items.Length / 3 : items.Length / 2);
        vertices.Clear();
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

    private void Add(float x, float y, Rgba c) =>
        vertices.Add(new VertexPositionColor(new Vector3(x, y, 0), new Color(c.R, c.G, c.B, c.A)));
}
