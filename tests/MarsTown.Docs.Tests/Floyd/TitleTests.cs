namespace MarsTown.Docs.Tests.Floyd;

public sealed class TitleTests
{
    [Fact]
    public void A_hash_line_inside_a_code_fence_is_not_the_title()
    {
        var title = MirrorPage.TitleOf("```\n# a shell comment\n```\n\n# The real title\n", "fallback");

        Assert.Equal("The real title", title);
    }
}
