namespace MarsTown.Scene;

/// <summary>What the sound control shows (015 FR-009): muted or not, and the volume in percent.</summary>
public sealed record SoundControlState(bool Muted, int VolumePercent);

/// <summary>
/// The sound control (015 D5, docs/style-guide/sound.md, mockup docs/mockups/2026-12-21/Sound.html): a box at the right
/// end of the ticker strip with a speaker, "Sound on" or "Sound off" and the volume. On shows one to three wave arcs by
/// volume, off a cross: the state is a shape and a word, not a color. Drawn in screen pixels, only in the game window.
/// </summary>
public static class SoundControl
{
    public const string ObjectId = "sound";

    /// <summary>The box's width; its height is the ticker strip's.</summary>
    public const int Width = 132;

    public const string OnText = "Sound on";
    public const string OffText = "Sound off";
    public const string Hint = "M or click: sound on/off. Wheel: volume";

    private const string Kind = "ticker";
    private const int ArcSegments = 6;

    /// <summary>The box at the right end of the ticker strip.</summary>
    public static Bounds Box(SceneSize size) =>
        new(size.Width - Width, size.Height - SceneBuilder.TickerStripHeight, size.Width, size.Height);

    /// <summary>The wave arcs drawn for a volume: none at 0, one to 30, two to 70, three above.</summary>
    public static int Arcs(int percent) => percent <= 0 ? 0 : percent <= 30 ? 1 : percent <= 70 ? 2 : 3;

    /// <summary>The control's primitives; hovered, with a second border and the tooltip above it.</summary>
    public static IReadOnlyList<Primitive> Draw(SoundControlState state, SceneSize size, bool hover)
    {
        ArgumentNullException.ThrowIfNull(state);
        var box = Box(size);
        var s = new Shapes(ObjectId, Kind);
        s.Polygon("sound_box", Shapes.Rect(box.Left, box.Top, box.Width, box.Height), Fill.Solid, Palette.TickerStrip, Palette.LabelBorder);
        if (hover)
        {
            s.Polygon("sound_hover", Shapes.Rect(box.Left + 4, box.Top + 4, box.Width - 8, box.Height - 8), Fill.Outline, Palette.CoreLid, Palette.CoreLid);
        }

        var (x, y) = (box.Left + 12, box.Top + 24);
        s.Polygon("sound_speaker", Shapes.Rect(x, y - 5, 6, 10), Fill.Solid, Palette.LabelText, Palette.LabelText);
        s.Polygon("sound_cone", [new(x + 6, y - 5), new(x + 14, y - 12), new(x + 14, y + 12), new(x + 6, y + 5)], Fill.Solid, Palette.LabelText, Palette.LabelText);
        if (state.Muted)
        {
            s.Polygon("sound_cross", [new(x + 19, y - 5), new(x + 21, y - 7), new(x + 33, y + 5), new(x + 31, y + 7)], Fill.Solid, Palette.LabelText, Palette.LabelText);
            s.Polygon("sound_cross", [new(x + 19, y + 5), new(x + 31, y - 7), new(x + 33, y - 5), new(x + 21, y + 7)], Fill.Solid, Palette.LabelText, Palette.LabelText);
        }
        else
        {
            for (var k = 0; k < Arcs(state.VolumePercent); k++)
            {
                Arc(s, $"sound_arc{k + 1}", new Point2(x + 14, y), 7 + (5 * k));
            }
        }

        s.Text("sound_label", state.Muted ? OffText : OnText, new Point2(box.Left + 50, box.Top + 20), 1, Palette.LabelText);
        s.Text("sound_volume", $"Volume {state.VolumePercent}%", new Point2(box.Left + 12, box.Top + 46), 1, Palette.PercentText);
        return hover ? [.. s.Items, .. Tooltip.Primitives(Hint, new Point2(box.Right - 4, box.Top - 30), size.Width)] : s.Items;
    }

    /// <summary>One wave arc of radius <paramref name="radius"/> right of the cone, from -45 to 45 degrees, 3 px thick.</summary>
    private static void Arc(Shapes s, string part, Point2 center, int radius)
    {
        Point2 At(int step, double r)
        {
            var angle = (-45 + (90.0 * step / ArcSegments)) * Math.PI / 180;
            return new Point2(center.X + (int)Math.Round(r * Math.Cos(angle), MidpointRounding.AwayFromZero), center.Y + (int)Math.Round(r * Math.Sin(angle), MidpointRounding.AwayFromZero));
        }

        for (var k = 0; k < ArcSegments; k++)
        {
            s.Polygon(part, [At(k, radius - 1), At(k, radius + 2), At(k + 1, radius + 2), At(k + 1, radius - 1)], Fill.Solid, Palette.LabelText, Palette.LabelText);
        }
    }
}
