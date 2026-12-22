namespace MarsTown.Scene;

/// <summary>The hover tooltip drawn with the same primitives as labels (research R7).</summary>
public static class Tooltip
{
    private const int Gap = 12;

    /// <summary>A label box with the text below and to the right of the mouse, or to its left near the right edge.</summary>
    public static IReadOnlyList<Primitive> Primitives(string text, Point2 mouse) => Primitives(text, mouse, SceneBuilder.Width);

    /// <summary>As <see cref="Primitives(string, Point2)"/>, kept inside a window <paramref name="width"/> pixels wide (US11).</summary>
    public static IReadOnlyList<Primitive> Primitives(string text, Point2 mouse, int width)
    {
        ArgumentNullException.ThrowIfNull(text);
        var (textWidth, _) = BitmapFont.Measure(text, 1);
        var center = mouse.X + Gap + textWidth + 8 > width
            ? mouse.X - Gap - (textWidth / 2) - 4
            : mouse.X + Gap + (textWidth / 2) + 4;
        var left = center - (textWidth / 2) - 4;
        center += Math.Clamp(left, 0, Math.Max(0, width - textWidth - 8)) - left;
        var shapes = new Shapes("tooltip", "tooltip");
        shapes.Label(text, center, mouse.Y + Gap + 13, Palette.CoreLid, Palette.LabelText);
        return shapes.Labels;
    }
}
