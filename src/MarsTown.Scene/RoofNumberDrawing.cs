using System.Globalization;

namespace MarsTown.Scene;

/// <summary>
/// Feature 012 US7 (FR-024, FR-025): the feature number stenciled on the gray roof, dark on a light painted panel.
/// Each stroke is one rectangle in the roof plane with its sides along the roof's axes, so it has straight edges and
/// turns with the view.
/// </summary>
internal static class RoofNumberDrawing
{
    // Sizes in units of the roof: a unit is 1/16 tile, 2 pixels along x and 1 along y at view 0.
    private const double UnitTiles = 1.0 / 16;
    private const int DigitWidth = 6;
    private const int DigitHeight = 10;
    private const int Stroke = 2;

    /// <summary>The stencil's gap in a bar: 1 pixel along x.</summary>
    private const double Slit = 0.5;

    /// <summary>The panel above and below the digits.</summary>
    private const int Margin = 1;

    /// <summary>A digit and the space after it.</summary>
    private const int Advance = DigitWidth + Stroke;

    private const int PanelHeight = DigitHeight + (2 * Margin);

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

        Point2[] Rect(double x, int y, double right, int bottom)
        {
            Point2 At(double column, int line) => o.Frame.Project(o.Tile.X + left + (column * unit), o.Tile.Y + top + (line * unit));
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
                o.Body.Polygon("roof_number", Rect(x + l, Margin + t, x + r, Margin + b), Fill.Solid, Palette.RoofNumber, bare);
            }
        }
    }

    /// <summary>
    /// The rectangles of a digit. The stencil's gap is a notch in a bar that has an upright at both ends: every piece
    /// stays joined to its digit, so none reads as a stray dash.
    /// </summary>
    private static IEnumerable<(double Left, int Top, double Right, int Bottom)> Strokes(string lit)
    {
        const int middle = (DigitHeight - Stroke) / 2;
        const int half = DigitHeight / 2;
        const int foot = DigitHeight - Stroke;
        bool upper = lit.Contains('f') && lit.Contains('b'), lower = lit.Contains('e') && lit.Contains('c');

        foreach (var (stroke, y, notched) in new[] { ('a', 0, upper), ('g', middle, false), ('d', foot, lower) })
        {
            if (!lit.Contains(stroke))
            {
                continue;
            }

            if (notched)
            {
                yield return (0, y, (DigitWidth - Slit) / 2, y + Stroke);
                yield return ((DigitWidth + Slit) / 2, y, DigitWidth, y + Stroke);
            }
            else
            {
                yield return (0, y, DigitWidth, y + Stroke);
            }
        }

        // Uprights overlap a middle bar so that the joint is solid.
        var (up, down) = lit.Contains('g') ? (middle + Stroke, middle) : (half, half);
        foreach (var (stroke, x, from, to) in new[]
        {
            ('f', 0, 0, up), ('b', DigitWidth - Stroke, 0, up),
            ('e', 0, down, DigitHeight), ('c', DigitWidth - Stroke, down, DigitHeight),
        })
        {
            if (lit.Contains(stroke))
            {
                yield return (x, from, x + Stroke, to);
            }
        }
    }
}
