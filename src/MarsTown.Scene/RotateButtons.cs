using MarsTown.Scene.Menu;

namespace MarsTown.Scene;

/// <summary>
/// The two rotate buttons (004 FR-032): 68 px squares in the menu button's style 16 px from the right edge and the ticker strip,
/// each with a curved arrow that points its way. One click is one step.
/// </summary>
public static class RotateButtons
{
    public const string Kind = "rotate";

    /// <summary>The gap to the right edge of the window and to the ticker strip.</summary>
    private const int Margin = 16;

    private const int Radius = 18;
    private const int ArcSegments = 8;
    private const int FirstDegrees = 150;
    private const int LastDegrees = 390;

    private static int Side => MenuLayout.ButtonSide;

    public static Bounds Left(SceneSize size) => Button(size, 1);

    public static Bounds Right(SceneSize size) => Button(size, 0);

    /// <summary>The step of the button under <paramref name="point"/>: -1 left, 1 right, 0 none.</summary>
    public static int At(Point2 point, SceneSize size) =>
        Left(size).Contains(point) ? -1 : Right(size).Contains(point) ? 1 : 0;

    /// <summary>Both buttons; the one whose step is <paramref name="hover"/> with its hover look and tooltip.</summary>
    public static IReadOnlyList<Primitive> Draw(SceneSize size, int hover) =>
    [
        .. Draw("rotate:left", Left(size), mirrored: true, hover == -1),
        .. Draw("rotate:right", Right(size), mirrored: false, hover == 1),
        .. hover == 0 ? [] : Tooltip.Primitives(hover < 0 ? "Rotate left" : "Rotate right", new Point2((hover < 0 ? Left(size) : Right(size)).Left + 4, Right(size).Top - 30), size.Width),
    ];

    private static Bounds Button(SceneSize size, int fromRight)
    {
        var right = size.Width - Margin - (fromRight * Side);
        var bottom = size.Height - SceneBuilder.TickerStripHeight - Margin;
        return new Bounds(right - Side, bottom - Side, right, bottom);
    }

    /// <summary>The frame and a clockwise arrow open at the bottom; <paramref name="mirrored"/> makes it counterclockwise.</summary>
    private static IEnumerable<Primitive> Draw(string id, Bounds box, bool mirrored, bool hover)
    {
        var shapes = new Shapes(id, Kind);
        shapes.Polygon("rotate_button", Shapes.Rect(box.Left, box.Top, box.Width, box.Height), Fill.Solid, Palette.TickerStrip, MenuColors.Edge);
        if (hover)
        {
            shapes.Polygon("rotate_button_hover", Shapes.Rect(box.Left + 4, box.Top + 4, box.Width - 8, box.Height - 8), Fill.Outline, MenuColors.Accent, MenuColors.Accent);
        }

        var half = hover ? 3 : 2;
        var center = new Point2(box.Left + (box.Width / 2), box.Top + (box.Height / 2));
        Point2 At(double degrees, double radius)
        {
            var angle = degrees * Math.PI / 180;
            var x = (int)Math.Round(radius * Math.Cos(angle), MidpointRounding.AwayFromZero);
            var y = (int)Math.Round(radius * Math.Sin(angle), MidpointRounding.AwayFromZero);
            return new Point2(center.X + (mirrored ? -x : x), center.Y + y);
        }

        for (var k = 0; k < ArcSegments; k++)
        {
            var from = FirstDegrees + (k * (LastDegrees - FirstDegrees) / ArcSegments);
            var to = FirstDegrees + ((k + 1) * (LastDegrees - FirstDegrees) / ArcSegments);
            shapes.Polygon("rotate_arrow", [At(from, Radius - half), At(from, Radius + half), At(to, Radius + half), At(to, Radius - half)], Fill.Solid, MenuColors.Text, MenuColors.Text);
        }

        // The head carries on past the end of the arc, along its direction of travel.
        shapes.Polygon("rotate_head", [At(LastDegrees, Radius - half - 6), At(LastDegrees, Radius + half + 6), At(LastDegrees + 40, Radius)], Fill.Solid, MenuColors.Text, MenuColors.Text);
        return shapes.Items;
    }
}
