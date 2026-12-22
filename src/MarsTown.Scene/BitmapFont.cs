namespace MarsTown.Scene;

/// <summary>A filled rectangle in whole pixels.</summary>
public readonly record struct PixelRect(int X, int Y, int Width, int Height);

/// <summary>A built-in 5x7 pixel font drawn as rectangles, so text needs no asset files (research R3).</summary>
public static class BitmapFont
{
    public const int GlyphWidth = 5;
    public const int GlyphHeight = 7;
    public const int Advance = 6;

    private const string Box = "11111 10001 10001 10001 10001 10001 11111";

    private static readonly Dictionary<char, string> Glyphs = new Dictionary<char, string>
    {
        [' '] = "00000 00000 00000 00000 00000 00000 00000",
        ['!'] = "00100 00100 00100 00100 00100 00000 00100",
        ['"'] = "01010 01010 01010 00000 00000 00000 00000",
        ['#'] = "01010 01010 11111 01010 11111 01010 01010",
        ['$'] = "00100 01111 10100 01110 00101 11110 00100",
        ['%'] = "11000 11001 00010 00100 01000 10011 00011",
        ['&'] = "01100 10010 10100 01000 10101 10010 01101",
        ['\''] = "01100 00100 01000 00000 00000 00000 00000",
        ['('] = "00010 00100 01000 01000 01000 00100 00010",
        [')'] = "01000 00100 00010 00010 00010 00100 01000",
        ['*'] = "00000 00100 10101 01110 10101 00100 00000",
        ['+'] = "00000 00100 00100 11111 00100 00100 00000",
        [','] = "00000 00000 00000 00000 01100 00100 01000",
        ['-'] = "00000 00000 00000 11111 00000 00000 00000",
        ['.'] = "00000 00000 00000 00000 00000 01100 01100",
        ['/'] = "00000 00001 00010 00100 01000 10000 00000",
        ['0'] = "01110 10001 10011 10101 11001 10001 01110",
        ['1'] = "00100 01100 00100 00100 00100 00100 01110",
        ['2'] = "01110 10001 00001 00010 00100 01000 11111",
        ['3'] = "11111 00010 00100 00010 00001 10001 01110",
        ['4'] = "00010 00110 01010 10010 11111 00010 00010",
        ['5'] = "11111 10000 11110 00001 00001 10001 01110",
        ['6'] = "00110 01000 10000 11110 10001 10001 01110",
        ['7'] = "11111 00001 00010 00100 01000 01000 01000",
        ['8'] = "01110 10001 10001 01110 10001 10001 01110",
        ['9'] = "01110 10001 10001 01111 00001 00010 01100",
        [':'] = "00000 01100 01100 00000 01100 01100 00000",
        [';'] = "00000 01100 01100 00000 01100 00100 01000",
        ['<'] = "00010 00100 01000 10000 01000 00100 00010",
        ['='] = "00000 00000 11111 00000 11111 00000 00000",
        ['>'] = "01000 00100 00010 00001 00010 00100 01000",
        ['?'] = "01110 10001 00001 00010 00100 00000 00100",
        ['@'] = "01110 10001 00001 01101 10101 10101 01110",
        ['A'] = "01110 10001 10001 10001 11111 10001 10001",
        ['B'] = "11110 10001 10001 11110 10001 10001 11110",
        ['C'] = "01110 10001 10000 10000 10000 10001 01110",
        ['D'] = "11100 10010 10001 10001 10001 10010 11100",
        ['E'] = "11111 10000 10000 11110 10000 10000 11111",
        ['F'] = "11111 10000 10000 11110 10000 10000 10000",
        ['G'] = "01110 10001 10000 10111 10001 10001 01111",
        ['H'] = "10001 10001 10001 11111 10001 10001 10001",
        ['I'] = "01110 00100 00100 00100 00100 00100 01110",
        ['J'] = "00111 00010 00010 00010 00010 10010 01100",
        ['K'] = "10001 10010 10100 11000 10100 10010 10001",
        ['L'] = "10000 10000 10000 10000 10000 10000 11111",
        ['M'] = "10001 11011 10101 10101 10001 10001 10001",
        ['N'] = "10001 10001 11001 10101 10011 10001 10001",
        ['O'] = "01110 10001 10001 10001 10001 10001 01110",
        ['P'] = "11110 10001 10001 11110 10000 10000 10000",
        ['Q'] = "01110 10001 10001 10001 10101 10010 01101",
        ['R'] = "11110 10001 10001 11110 10100 10010 10001",
        ['S'] = "01111 10000 10000 01110 00001 00001 11110",
        ['T'] = "11111 00100 00100 00100 00100 00100 00100",
        ['U'] = "10001 10001 10001 10001 10001 10001 01110",
        ['V'] = "10001 10001 10001 10001 10001 01010 00100",
        ['W'] = "10001 10001 10001 10101 10101 10101 01010",
        ['X'] = "10001 10001 01010 00100 01010 10001 10001",
        ['Y'] = "10001 10001 10001 01010 00100 00100 00100",
        ['Z'] = "11111 00001 00010 00100 01000 10000 11111",
        ['['] = "01110 01000 01000 01000 01000 01000 01110",
        ['\\'] = "00000 10000 01000 00100 00010 00001 00000",
        [']'] = "01110 00010 00010 00010 00010 00010 01110",
        ['^'] = "00100 01010 10001 00000 00000 00000 00000",
        ['_'] = "00000 00000 00000 00000 00000 00000 11111",
        ['`'] = "01000 00100 00010 00000 00000 00000 00000",
        ['a'] = "00000 00000 01110 00001 01111 10001 01111",
        ['b'] = "10000 10000 10110 11001 10001 10001 11110",
        ['c'] = "00000 00000 01110 10000 10000 10001 01110",
        ['d'] = "00001 00001 01101 10011 10001 10001 01111",
        ['e'] = "00000 00000 01110 10001 11111 10000 01110",
        ['f'] = "00110 01001 01000 11100 01000 01000 01000",
        ['g'] = "00000 01111 10001 10001 01111 00001 01110",
        ['h'] = "10000 10000 10110 11001 10001 10001 10001",
        ['i'] = "00100 00000 01100 00100 00100 00100 01110",
        ['j'] = "00010 00000 00110 00010 00010 10010 01100",
        ['k'] = "10000 10000 10010 10100 11000 10100 10010",
        ['l'] = "01100 00100 00100 00100 00100 00100 01110",
        ['m'] = "00000 00000 11010 10101 10101 10001 10001",
        ['n'] = "00000 00000 10110 11001 10001 10001 10001",
        ['o'] = "00000 00000 01110 10001 10001 10001 01110",
        ['p'] = "00000 00000 11110 10001 11110 10000 10000",
        ['q'] = "00000 00000 01101 10011 01111 00001 00001",
        ['r'] = "00000 00000 10110 11001 10000 10000 10000",
        ['s'] = "00000 00000 01110 10000 01110 00001 11110",
        ['t'] = "01000 01000 11100 01000 01000 01001 00110",
        ['u'] = "00000 00000 10001 10001 10001 10011 01101",
        ['v'] = "00000 00000 10001 10001 10001 01010 00100",
        ['w'] = "00000 00000 10001 10001 10101 10101 01010",
        ['x'] = "00000 00000 10001 01010 00100 01010 10001",
        ['y'] = "00000 00000 10001 10001 01111 00001 01110",
        ['z'] = "00000 00000 11111 00010 00100 01000 11111",
        ['{'] = "00010 00100 00100 01000 00100 00100 00010",
        ['|'] = "00100 00100 00100 00100 00100 00100 00100",
        ['}'] = "01000 00100 00100 00010 00100 00100 01000",
        ['~'] = "00000 00000 01000 10101 00010 00000 00000",
        ['·'] = "00000 00000 00000 01100 01100 00000 00000",
    }.Validated();

    public static bool HasGlyph(char c) => Glyphs.ContainsKey(c);

    /// <summary>The rectangles that draw <paramref name="text"/> with its top-left corner at <paramref name="origin"/>.</summary>
    public static IReadOnlyList<PixelRect> Rectangles(string text, Point2 origin, int scale)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentOutOfRangeException.ThrowIfLessThan(scale, 1);
        var count = 0;
        foreach (var c in text)
        {
            count += RunsOf(c).Length;
        }

        var rects = new List<PixelRect>(count);
        for (var i = 0; i < text.Length; i++)
        {
            var left = origin.X + (i * Advance * scale);
            foreach (var run in RunsOf(text[i]))
            {
                rects.Add(new PixelRect(left + (run.Column * scale), origin.Y + (run.Row * scale), run.Length * scale, scale));
            }
        }

        return rects;
    }

    /// <summary>One horizontal run of lit pixels in a glyph, in glyph cells.</summary>
    private readonly record struct Run(int Column, int Row, int Length);

    /// <summary>Each glyph's runs, row by row and left to right, parsed once from <see cref="Glyphs"/>.</summary>
    private static readonly Dictionary<char, Run[]> GlyphRuns = Glyphs.ToDictionary(g => g.Key, g => Parse(g.Value));

    private static readonly Run[] BoxRuns = Parse(Box);

    private static Run[] RunsOf(char c) => GlyphRuns.GetValueOrDefault(c) ?? BoxRuns;

    private static Run[] Parse(string bits)
    {
        var runs = new List<Run>();
        var rows = bits.Split(' ');
        for (var row = 0; row < GlyphHeight; row++)
        {
            AddRuns(runs, rows[row], row);
        }

        return [.. runs];
    }

    /// <summary>The drawn size of <paramref name="text"/>, with no gap after the last character.</summary>
    public static (int Width, int Height) Measure(string text, int scale)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.Length == 0 ? (0, 0) : (((text.Length * Advance) - 1) * scale, GlyphHeight * scale);
    }

    private static Dictionary<char, string> Validated(this Dictionary<char, string> glyphs)
    {
        foreach (var (c, bits) in glyphs.Append(new KeyValuePair<char, string>('\0', Box)))
        {
            var rows = bits.Split(' ');
            if (rows.Length != GlyphHeight || rows.Any(r => r.Length != GlyphWidth || r.Any(b => b is not ('0' or '1'))))
            {
                throw new InvalidOperationException($"glyph '{c}' is not {GlyphWidth} x {GlyphHeight} bits");
            }
        }

        return glyphs;
    }

    private static void AddRuns(List<Run> runs, string bits, int row)
    {
        var col = 0;
        while (col < GlyphWidth)
        {
            if (bits[col] != '1')
            {
                col++;
                continue;
            }

            var start = col;
            while (col < GlyphWidth && bits[col] == '1')
            {
                col++;
            }

            runs.Add(new Run(start, row, col - start));
        }
    }
}
