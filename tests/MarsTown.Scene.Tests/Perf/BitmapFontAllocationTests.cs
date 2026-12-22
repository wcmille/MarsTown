namespace MarsTown.Scene.Tests.Perf;

/// <summary>Every label is drawn through the font each frame, so drawing text allocates no more than the rectangles it returns.</summary>
public sealed class BitmapFontAllocationTests
{
    [Fact]
    public void Drawing_200_characters_allocates_no_more_than_a_list_of_its_rectangles()
    {
        var text = string.Concat(Enumerable.Repeat(BitmapFontPinTests.AllGlyphs, 3))[..200];
        IReadOnlyList<PixelRect> rects = [];

        var bytes = Allocations.Of(() => rects = BitmapFont.Rectangles(text, new Point2(3, 4), 2));
        var list = Allocations.Of(() =>
        {
            var grown = new List<PixelRect>();
            for (var i = 0; i < rects.Count; i++)
            {
                grown.Add(default);
            }
        });

        Assert.True(bytes <= list, $"{bytes} bytes for {rects.Count} rectangles; a list of them takes {list}");
    }
}
