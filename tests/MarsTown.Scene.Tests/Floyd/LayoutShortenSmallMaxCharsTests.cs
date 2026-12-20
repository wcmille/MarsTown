namespace MarsTown.Scene.Tests.Floyd;

public sealed class LayoutShortenSmallMaxCharsTests
{
    [Theory]
    [InlineData("abcdef", 0, "")]
    [InlineData("abcdef", 1, "a")]
    [InlineData("abcdef", 2, "ab")]
    [InlineData("abcdef", 3, "abc")]
    public void Shorten_never_exceeds_max_chars_when_max_chars_is_at_most_ellipsis_length(string text, int maxChars, string expected)
    {
        var label = Layout.Shorten(text, maxChars);

        Assert.Equal(expected, label.Text);
        Assert.Equal(text, label.FullName);
        Assert.True(label.Text.Length <= maxChars);
    }
}
