using System.Globalization;

namespace MarsTown.Scene;

/// <summary>
/// Feature 012 US7 (FR-024, FR-025): the feature number stenciled on a roof, dark on a light painted panel. Panel and
/// number are quads of ground points at the roof's height, so they lie in the roof plane and turn with it. The digits
/// are 4 by 5 cells: the 5 by 7 font of <see cref="BitmapFont"/> breaks up at the few pixels a roof gives each cell.
/// </summary>
internal static class RoofNumberDrawing
{
    private const int DigitWidth = 4;
    private const int DigitHeight = 5;

    /// <summary>A digit and the empty column after it.</summary>
    private const int Advance = DigitWidth + 1;

    /// <summary>The width, in cells, of the stencil's gap through the middle of a horizontal bar.</summary>
    private const double Gap = 0.4;

    /// <summary>The side of one cell in tiles; a number too long for the roof gets smaller cells.</summary>
    private const double CellTiles = 1.0 / 10;

    /// <summary>The share of the roof's side the panel may take.</summary>
    private const double MaxShare = 0.95;

    private static readonly string[][] Digits =
    [
        ["1111", "1001", "1001", "1001", "1111"],
        ["0010", "0110", "0010", "0010", "0111"],
        ["1111", "0001", "1111", "1000", "1111"],
        ["1111", "0001", "1111", "0001", "1111"],
        ["1001", "1001", "1111", "0001", "0001"],
        ["1111", "1000", "1111", "0001", "1111"],
        ["1111", "1000", "1111", "1001", "1111"],
        ["1111", "0001", "0010", "0100", "0100"],
        ["1111", "1001", "1111", "1001", "1111"],
        ["1111", "1001", "1111", "0001", "1111"],
    ];

    /// <summary>The panel and number on the roof of the building <paramref name="o"/>, <paramref name="height"/> pixels up.</summary>
    internal static void Draw(MapObject o, int number, int height)
    {
        var text = Math.Abs((long)number).ToString("000", CultureInfo.InvariantCulture);

        // Half a cell of panel shows all round the number.
        var (columns, lines) = (text.Length * Advance, DigitHeight + 1);
        var side = o.Size - (Layout.BuildingInset / 2.0);
        var cell = Math.Min(CellTiles, MaxShare * side / columns);
        var (left, top) = ((o.Size - (columns * cell)) / 2, (o.Size - (lines * cell)) / 2);

        Point2[] Quad(double x, double y, double wide, double tall)
        {
            Point2 At(double column, double line) => o.Frame.Project(o.Tile.X + left + (column * cell), o.Tile.Y + top + (line * cell));
            return Shapes.Lift([At(x, y), At(x + wide, y), At(x + wide, y + tall), At(x, y + tall)], height);
        }

        o.Body.Polygon("roof_panel", Quad(0, 0, columns, lines), Fill.Solid, Palette.RoofPanel, Palette.RoofPanelEdge);

        // No outline on the number: it would close the stencil's gaps.
        var bare = Palette.RoofNumber with { A = 0 };
        for (var i = 0; i < text.Length; i++)
        {
            var glyph = Digits[text[i] - '0'];
            for (var row = 0; row < DigitHeight; row++)
            {
                foreach (var (from, to) in Strokes(glyph[row]))
                {
                    o.Body.Polygon("roof_number", Quad((i * Advance) + 0.5 + from, row + 0.5, to - from, 1), Fill.Solid, Palette.RoofNumber, bare);
                }
            }
        }
    }

    /// <summary>The inked spans of one row of a digit, in cells; a whole bar is broken in its middle, a stencil's gap.</summary>
    private static IEnumerable<(double From, double To)> Strokes(string row)
    {
        if (row.All(c => c == '1'))
        {
            yield return (0, (DigitWidth - Gap) / 2);
            yield return ((DigitWidth + Gap) / 2, DigitWidth);
            yield break;
        }

        for (var start = row.IndexOf('1'); start >= 0; start = row.IndexOf('1', start))
        {
            var end = row.IndexOf('0', start);
            end = end < 0 ? row.Length : end;
            yield return (start, end);
            start = end;
        }
    }
}
