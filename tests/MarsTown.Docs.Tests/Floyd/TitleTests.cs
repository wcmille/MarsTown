namespace MarsTown.Docs.Tests.Floyd;

public sealed class TitleTests
{
    [Fact]
    public void A_hash_line_inside_a_code_fence_is_not_the_title()
    {
        var title = MirrorPage.TitleOf("```\n# a shell comment\n```\n\n# The real title\n", "fallback");

        Assert.Equal("The real title", title);
    }

    [Fact]
    public void Bare_carriage_return_does_not_leak_into_the_title()
    {
        var title = MirrorPage.TitleOf("# Title\rBody\r", "fallback");

        Assert.Equal("Title", title);
    }

    [Fact]
    public void Trailing_atx_hashes_are_stripped_from_the_title()
    {
        var title = MirrorPage.TitleOf("# Title ##\n", "fallback");

        Assert.Equal("Title", title);
    }
}
