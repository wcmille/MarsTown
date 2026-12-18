using System.Globalization;

namespace MarsTown.Scene;

/// <summary>
/// Feature 012 US7 (FR-024, FR-025): the feature number stenciled on the gray roof, dark on a light painted panel.
/// Each stroke is one rectangle in the roof plane with its sides along the roof's axes, so it has straight edges and
/// turns with the view. At the even views every corner is a whole pixel.
/// </summary>
internal static class RoofNumberDrawing
{
    // Sizes in units of the roof: a unit is 1/16 tile, 2 pixels along x and 1 along y at view 0.
    private const double UnitTiles = 1.0 / 16;
    private const int DigitWidth = 6;
    private const int DigitHeight = 16;
    private const int Stroke = 2;

    /// <summary>The stencil's gap, a notch at the left corners of a digit; also the panel above and below the digits.</summary>
    private const int Gap = 1;

    /// <summary>A digit and the space after it.</summary>
    private const int Advance = DigitWidth + Stroke;

    private const int PanelHeight = DigitHeight + (2 * Gap);

    /// <summary>The seven strokes of each digit: top, upper right, lower right, bottom, lower left, upper left, middle.</summary>
    private static readonly string[] Digits =
    [
        "abcdef", "bc", "abged", "abgcd", "fgbc", "afgcd", "afgedc", "abc", "abcdefg", "abcdfg",
    ];

    /// <summary>The panel and number on the roof of the building <paramref name="o"/>, <paramref name="height"/> pixels up.</summary>
    internal static void Draw(MapObject o, int number, int height)
    {
        var text = Math.Abs((long)number).ToString("000", CultureInfo.InvariantCulture);
        var columns = text.Length * Advance;
        var side = o.Size - (Layout.BuildingInset / 2.0);

        // The panel takes the roof's whole width; a number too long for it gets smaller units.
        var unit = Math.Min(UnitTiles, side / columns);
        var (left, top) = ((o.Size - (columns * unit)) / 2, (o.Size - (PanelHeight * unit)) / 2);

        Point2[] Rect(int x, int y, int right, int bottom)
        {
            Point2 At(int column, int line) => o.Frame.Project(o.Tile.X + left + (column * unit), o.Tile.Y + top + (line * unit));
            return Shapes.Lift([At(x, y), At(right, y), At(right, bottom), At(x, bottom)], height);
        }

        o.Body.Polygon("roof_panel", Rect(0, 0, columns, PanelHeight), Fill.Solid, Palette.RoofPanel, Palette.RoofPanelEdge);

        // No outline on a stroke: it would blur its edges and close the gaps.
        var bare = Palette.RoofNumber with { A = 0 };
        for (var i = 0; i < text.Length; i++)
        {
            var x = (i * Advance) + (Stroke / 2);
            foreach (var (l, t, r, b) in Strokes(Digits[text[i] - '0']))
            {
                o.Body.Polygon("roof_number", Rect(x + l, Gap + t, x + r, Gap + b), Fill.Solid, Palette.RoofNumber, bare);
            }
        }
    }

    /// <summary>
    /// The rectangles of a digit: one solid shape, with the stencil's notch where the left uprights meet the top and
    /// bottom bars. More gaps split a digit into two rows at this size.
    /// </summary>
    private static IEnumerable<(int Left, int Top, int Right, int Bottom)> Strokes(string lit)
    {
        const int middle = (DigitHeight - Stroke) / 2;
        const int half = DigitHeight / 2;
        const int foot = DigitHeight - Stroke;

        foreach (var (stroke, y) in new[] { ('a', 0), ('g', middle), ('d', foot) })
        {
            if (lit.Contains(stroke))
            {
                yield return (0, y, DigitWidth, y + Stroke);
            }
        }

        var upperLeft = lit.Contains('a') ? Stroke + Gap : 0;
        var lowerLeft = lit.Contains('d') ? foot - Gap : DigitHeight;
        foreach (var (stroke, x, from, to) in new[]
        {
            ('f', 0, upperLeft, half), ('b', DigitWidth - Stroke, 0, half),
            ('e', 0, half, lowerLeft), ('c', DigitWidth - Stroke, half, DigitHeight),
        })
        {
            if (lit.Contains(stroke))
            {
                yield return (x, from, x + Stroke, to);
            }
        }
    }
}
