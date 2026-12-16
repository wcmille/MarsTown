namespace MarsTown.Scene;

/// <summary>The hover tooltip drawn with the same primitives as labels (research R7).</summary>
public static class Tooltip
{
    private const int Gap = 12;

    /// <summary>A label box with the text below and to the right of the mouse, or to its left near the right edge.</summary>
    public static IReadOnlyList<Primitive> Primitives(string text, Point2 mouse)
    {
        ArgumentNullException.ThrowIfNull(text);
        var (width, _) = BitmapFont.Measure(text, 1);
        var center = mouse.X + Gap + (width / 2) + 4 + width + 8 > SceneBuilder.Width
            ? mouse.X - Gap - (width / 2) - 4
            : mouse.X + Gap + (width / 2) + 4;
        var shapes = new Shapes("tooltip", "tooltip");
        shapes.Label(text, center, mouse.Y + Gap + 13, Palette.CoreLid, Palette.LabelText);
        return shapes.Items;
    }
}
