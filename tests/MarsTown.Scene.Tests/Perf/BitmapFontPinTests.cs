using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace MarsTown.Scene.Tests.Perf;

/// <summary>
/// Pins every rectangle the font draws, for every glyph and the box of a character it lacks, at two scales and an
/// offset origin, so a faster drawing path draws exactly what the old one did.
/// </summary>
public sealed class BitmapFontPinTests
{
    /// <summary>Every printable ASCII character, the middle dot and one character with no glyph.</summary>
    internal static readonly string AllGlyphs = new([.. Enumerable.Range(32, 95).Select(i => (char)i), '·', '\u2603']);

    [Theory]
    [InlineData(1, "57F34210")]
    [InlineData(3, "B7CB2D0D")]
    public void Every_glyph_draws_the_pinned_rectangles(int scale, string pin)
    {
        var text = new StringBuilder();
        foreach (var r in BitmapFont.Rectangles(AllGlyphs, new Point2(-7, 11), scale))
        {
            text.Append(CultureInfo.InvariantCulture, $"{r.X},{r.Y},{r.Width},{r.Height};");
        }

        Assert.Equal(pin, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())))[..8]);
    }
}
