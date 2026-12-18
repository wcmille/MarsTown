using System.Globalization;

namespace MarsTown.Scene;

/// <summary>
/// Feature 012 US7 (FR-024, FR-025): the feature number on the gray roof, dark on a light painted panel, inside the one
/// quadrant of the roof with the highest tx and ty. Each stroke is a rectangle in the roof plane with its sides along the
/// roof's axes, so it has straight edges and turns with the view. The quadrant has no room for stencil gaps.
/// </summary>
internal static class RoofNumberDrawing
{
    // Sizes in units of the roof: a unit is 1/16 tile, 2 pixels along x and 1 along y at view 0.
    private const double UnitTiles = 1.0 / 16;
    /// <summary>The same gap from the panel to each of the two roof edges it sits by.</summary>
    private const int EdgeMargin = 1;

    private const int DigitWidth = 3;
    private const int DigitHeight = 5;

    /// <summary>A digit and the space after it.</summary>
    private const int Advance = DigitWidth + 1;

    private const int PanelHeight = DigitHeight + 2;

    /// <summary>The seven strokes of each digit: top, upper right, lower right, bottom, lower left, upper left, middle.</summary>
    private static readonly string[] Digits =
    [
        "abcdef", "bc", "abged", "abgcd", "fgbc", "afgcd", "afgedc", "abc", "abcdefg", "abcdfg",
    ];

    private static readonly (char Stroke, int Left, int Top, int Right, int Bottom)[] Strokes =
    [
        ('a', 0, 0, 3, 1), ('g', 0, 2, 3, 3), ('d', 0, 4, 3, 5),
        ('f', 0, 0, 1, 3), ('b', 2, 0, 3, 3), ('e', 0, 2, 1, 5), ('c', 2, 2, 3, 5),
    ];

    /// <summary>The panel and number on the roof of the building <paramref name="o"/>, <paramref name="height"/> pixels up.</summary>
    internal static void Draw(MapObject o, int number, int height)
    {
        var text = Math.Abs((long)number).ToString("000", CultureInfo.InvariantCulture);
        var columns = text.Length * Advance;

        // The quadrant runs from the roof's middle to its far corner in tx and ty; a long number gets smaller units.
        var middle = o.Size / 2.0;
        var quadrant = (o.Size - (Layout.BuildingInset / 2.0)) / 2;
        var unit = Math.Min(UnitTiles, quadrant / columns);
        var far = middle + quadrant - (EdgeMargin * unit);
        var (left, top) = (far - (columns * unit), far - (PanelHeight * unit));

        Point2[] Rect(double x, int y, double right, int bottom)
        {
            Point2 At(double column, int line) => o.Frame.Project(o.Tile.X + left + (column * unit), o.Tile.Y + top + (line * unit));
            return Shapes.Lift([At(x, y), At(right, y), At(right, bottom), At(x, bottom)], height);
        }

        o.Body.Polygon("roof_panel", Rect(0, 0, columns, PanelHeight), Fill.Solid, Palette.RoofPanel, Palette.RoofPanelEdge);

        // No outline on a stroke: it would blur its edges.
        var bare = Palette.RoofNumber with { A = 0 };
        for (var i = 0; i < text.Length; i++)
        {
            var x = (i * Advance) + 0.5;
            foreach (var (stroke, l, t, r, b) in Strokes)
            {
                if (Digits[text[i] - '0'].Contains(stroke))
                {
                    o.Body.Polygon("roof_number", Rect(x + l, 1 + t, x + r, 1 + b), Fill.Solid, Palette.RoofNumber, bare);
                }
            }
        }
    }
}
