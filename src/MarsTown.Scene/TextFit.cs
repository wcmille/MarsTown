namespace MarsTown.Scene;

/// <summary>Cuts a line of <see cref="BitmapFont"/> text to a box width (issue 13: one rule for the ticker, the menu and the desk).</summary>
public static class TextFit
{
    /// <summary>
    /// <paramref name="text"/> on one line, line breaks drawn as spaces, cut to <paramref name="width"/> pixels at
    /// <paramref name="scale"/>: kept when it fits, otherwise the most characters that fit, ending in "..." when more
    /// than three fit, and nothing when not even one does.
    /// </summary>
    public static string Fit(string text, int width, int scale = 1)
    {
        ArgumentNullException.ThrowIfNull(text);
        var line = text.ReplaceLineEndings(" ");
        if (BitmapFont.Measure(line, scale).Width <= width)
        {
            return line;
        }

        // n glyphs measure (Advance * n - 1) * scale pixels, so n fit while n <= (width / scale + 1) / Advance;
        // Shorten gives nothing for a count of 0 or less, and a plain cut for 1 to 3.
        return Layout.Shorten(line, ((width / scale) + 1) / BitmapFont.Advance).Text;
    }
}
