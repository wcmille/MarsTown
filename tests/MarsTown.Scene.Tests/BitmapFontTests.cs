namespace MarsTown.Scene.Tests;

/// <summary>Task T011: the built-in 5x7 font draws text as rectangles, with no asset files (research R3, FR-013).</summary>
public class BitmapFontTests
{
    [Fact]
    public void Every_printable_ascii_character_and_the_middle_dot_has_a_glyph()
    {
        var missing = Enumerable.Range(32, 95).Select(i => (char)i).Append('·').Where(c => !BitmapFont.HasGlyph(c));

        Assert.Empty(missing);
    }

    [Fact]
    public void Every_glyph_stays_inside_its_five_by_seven_cell()
    {
        foreach (var c in Enumerable.Range(32, 95).Select(i => (char)i).Append('·'))
        {
            var outside = BitmapFont.Rectangles(c.ToString(), new Point2(0, 0), 1)
                .Where(r => r.X < 0 || r.Y < 0 || r.X + r.Width > 5 || r.Y + r.Height > 7);
            Assert.True(!outside.Any(), $"glyph '{c}' draws outside its cell");
        }
    }

    [Fact]
    public void A_glyph_is_drawn_as_one_rectangle_per_run_of_pixels_in_a_row()
    {
        Assert.Equal(
            [
                new PixelRect(11, 20, 3, 1),
                new PixelRect(12, 21, 1, 1),
                new PixelRect(12, 22, 1, 1),
                new PixelRect(12, 23, 1, 1),
                new PixelRect(12, 24, 1, 1),
                new PixelRect(12, 25, 1, 1),
                new PixelRect(11, 26, 3, 1),
            ],
            BitmapFont.Rectangles("I", new Point2(10, 20), 1));
    }

    [Fact]
    public void Text_is_scaled_by_a_whole_number_and_advances_six_pixels_per_character_at_scale_one()
    {
        Assert.Equal(
            [new PixelRect(100, 6, 10, 2), new PixelRect(112, 6, 10, 2)],
            BitmapFont.Rectangles("--", new Point2(100, 0), 2));
    }

    [Fact]
    public void A_space_draws_nothing_but_still_advances()
    {
        Assert.Equal([new PixelRect(12, 3, 5, 1)], BitmapFont.Rectangles("  -", new Point2(0, 0), 1));
    }

    [Fact]
    public void An_unknown_character_draws_a_box()
    {
        var rects = BitmapFont.Rectangles("中", new Point2(0, 0), 1);

        Assert.False(BitmapFont.HasGlyph('中'));
        Assert.Equal(12, rects.Count);
        Assert.Equal(new PixelRect(0, 0, 5, 1), rects[0]);
        Assert.Equal(new PixelRect(0, 1, 1, 1), rects[1]);
        Assert.Equal(new PixelRect(4, 1, 1, 1), rects[2]);
        Assert.Equal(new PixelRect(0, 6, 5, 1), rects[^1]);
    }

    [Theory]
    [InlineData("", 1, 0, 0)]
    [InlineData("a", 1, 5, 7)]
    [InlineData("ab", 1, 11, 7)]
    [InlineData("ab", 2, 22, 14)]
    public void Measure_gives_the_drawn_size_without_a_trailing_gap(string text, int scale, int width, int height)
    {
        Assert.Equal((width, height), BitmapFont.Measure(text, scale));
    }
}
