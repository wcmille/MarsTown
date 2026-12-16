using System.Globalization;
using System.Text;

namespace MarsTown.Scene;

/// <summary>A stable text form of a scene, one line per primitive, for comparing scenes.</summary>
public static class SceneText
{
    public static string Serialize(Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        var text = new StringBuilder();
        Line(text, $"scene {scene.Width}x{scene.Height}");
        if (scene.Banner is not null)
        {
            Line(text, $"banner {scene.Banner}");
        }

        foreach (var primitive in scene.Primitives)
        {
            Line(text, Describe(primitive));
        }

        return text.ToString();
    }

    private static string Describe(Primitive primitive) => primitive switch
    {
        PolygonPrimitive p => Invariant(
            $"polygon {Head(p)} {p.Fill.ToString().ToLowerInvariant()} {Hex(p.Color)} {Hex(p.OutlineColor)}{(p.Dashed ? " dashed" : "")} {string.Join(' ', p.Points.Select(Point))}"),
        LinePrimitive l => Invariant(
            $"line {Head(l)} {Hex(l.Color)}{(l.Dashed ? " dashed" : "")}{(l.Faint ? " faint" : "")} {Point(l.From)} {Point(l.To)}"),
        TextPrimitive t => Invariant($"text {Head(t)} {Hex(t.Color)} x{t.Scale} {Point(t.Position)} {t.Text}"),
        SpritePrimitive s => Invariant($"sprite {Head(s)} {s.Key} {Point(s.TopLeft)} {s.Width}x{s.Height} {s.Path}"),
        _ => throw new ArgumentOutOfRangeException(nameof(primitive), primitive.GetType().Name, "unknown primitive type"),
    };

    private static string Head(Primitive p) => $"{p.ObjectId} {p.Kind} {p.Part}";

    private static string Hex(Rgba c) => Invariant($"#{c.R:x2}{c.G:x2}{c.B:x2}{c.A:x2}");

    private static string Point(Point2 p) => Invariant($"{p.X},{p.Y}");

    private static string Invariant(FormattableString s) => s.ToString(CultureInfo.InvariantCulture);

    private static void Line(StringBuilder text, string line) => text.Append(line).Append('\n');
}
