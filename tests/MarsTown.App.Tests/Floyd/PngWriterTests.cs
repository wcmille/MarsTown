namespace MarsTown.Game.Tests.Floyd;

public sealed class PngWriterTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(0, 1)]
    [InlineData(-1, 1)]
    public void Zero_or_negative_dimensions_are_rejected(int width, int height)
    {
        var image = new RgbaImage(width, height, []);

        Assert.Throws<ArgumentException>(() => PngWriter.Encode(image));
    }

    [Fact]
    public void Overflowing_dimensions_are_rejected()
    {
        // 65536 * 16384 * 4 overflows 32-bit int to 0.
        var image = new RgbaImage(65536, 16384, []);

        Assert.Throws<ArgumentException>(() => PngWriter.Encode(image));
    }
}
