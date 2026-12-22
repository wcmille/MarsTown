namespace MarsTown.Scene.Tests;

/// <summary>
/// Issue 13: one rule cuts text to a pixel width for the ticker, the menu and the desk. Text that fits is kept; longer
/// text keeps as many characters as fit, ending in "..." when more than three fit; a box narrower than one character
/// gets nothing; line breaks are drawn as spaces.
/// </summary>
public sealed class TextFitTests
{
    private const string Letters = "abcdefghijklmnopqrstuvwxyz";

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void A_run_of_n_glyphs_measures_advance_times_n_less_one_pixels_times_the_scale(int scale)
    {
        // The fit count below rests on this: n characters fit when (Advance * n - 1) * scale <= width,
        // that is n <= (width / scale + 1) / Advance in whole numbers.
        for (var n = 1; n <= 20; n++)
        {
            Assert.Equal(((BitmapFont.Advance * n) - 1) * scale, BitmapFont.Measure(new string('a', n), scale).Width);
        }
    }

    [Theory]
    [InlineData(0, 1, "")]
    [InlineData(1, 1, "")]
    [InlineData(4, 1, "")]
    [InlineData(5, 1, "a")]
    [InlineData(6, 1, "a")]
    [InlineData(10, 1, "a")]
    [InlineData(11, 1, "ab")]
    [InlineData(17, 1, "abc")]
    [InlineData(18, 1, "abc")]
    [InlineData(22, 1, "abc")]
    [InlineData(23, 1, "a...")]
    [InlineData(29, 1, "ab...")]
    [InlineData(154, 1, "abcdefghijklmnopqrstuv...")]
    [InlineData(155, 1, Letters)]
    [InlineData(0, 2, "")]
    [InlineData(9, 2, "")]
    [InlineData(10, 2, "a")]
    [InlineData(21, 2, "a")]
    [InlineData(22, 2, "ab")]
    [InlineData(57, 2, "a...")]
    [InlineData(58, 2, "ab...")]
    [InlineData(14, 3, "")]
    [InlineData(15, 3, "a")]
    [InlineData(32, 3, "a")]
    [InlineData(33, 3, "ab")]
    [InlineData(51, 3, "abc")]
    [InlineData(69, 3, "a...")]
    public void Text_is_cut_to_the_exact_count_of_characters_that_fit(int width, int scale, string expected)
    {
        Assert.Equal(expected, TextFit.Fit(Letters, width, scale));
    }

    [Fact]
    public void A_cut_never_overflows_and_never_leaves_room_for_one_more_character()
    {
        for (var scale = 1; scale <= 3; scale++)
        {
            for (var width = 0; width <= 200; width++)
            {
                var fitted = TextFit.Fit(Letters, width, scale);
                Assert.True(BitmapFont.Measure(fitted, scale).Width <= width, $"'{fitted}' overflows {width} at scale {scale}");
                if (fitted != Letters)
                {
                    Assert.True(BitmapFont.Measure(new string('a', fitted.Length + 1), scale).Width > width, $"'{fitted}' wastes room in {width} at scale {scale}");
                }
            }
        }
    }

    [Theory]
    [InlineData("abc", 17)]
    [InlineData("", 0)]
    [InlineData(Letters, 155)]
    public void Text_that_fits_is_kept_as_it_is(string text, int width)
    {
        Assert.Equal(text, TextFit.Fit(text, width));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-100)]
    public void A_negative_width_gives_nothing(int width)
    {
        Assert.Equal(string.Empty, TextFit.Fit(Letters, width));
    }

    [Theory]
    [InlineData("ab\ncd", 100, "ab cd")]
    [InlineData("ab\r\ncd", 100, "ab cd")]
    [InlineData("abc\ndefgh", 29, "ab...")]
    public void Line_breaks_are_drawn_as_spaces(string text, int width, string expected)
    {
        Assert.Equal(expected, TextFit.Fit(text, width));
    }

    [Fact]
    public void A_space_before_the_ellipsis_is_dropped()
    {
        Assert.Equal("ab...", TextFit.Fit("ab cdefgh", 35));
    }

    [Fact]
    public void Null_text_is_refused()
    {
        Assert.Throws<ArgumentNullException>(() => TextFit.Fit(null!, 10));
    }
}
