using MarsTown.Farm.Plots;

namespace MarsTown.Farm.Tests.Floyd;

public sealed class TreemapEdgeCaseTests
{
    [Theory]
    [InlineData(10, 0)]
    [InlineData(0, 10)]
    [InlineData(1e20, 1)]
    public void Layout_produces_only_finite_rects_for_zero_or_extreme_weights(double first, double second)
    {
        var rects = Treemap.Layout([first, second], new PlotRect(0, 0, 100, 100));

        Assert.Equal(2, rects.Count);
        Assert.All(rects, r =>
        {
            Assert.True(double.IsFinite(r.X) && double.IsFinite(r.Y), $"non-finite origin: {r}");
            Assert.True(double.IsFinite(r.Width) && double.IsFinite(r.Height), $"non-finite size: {r}");
        });
    }
}
