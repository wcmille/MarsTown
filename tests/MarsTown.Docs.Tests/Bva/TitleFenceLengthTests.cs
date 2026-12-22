namespace MarsTown.Docs.Tests.Bva;

public sealed class TitleFenceLengthTests
{
    // Boundary: a line inside a fenced block that is itself a fence of shorter length (```` vs ```) or a fence with an
    // info string. The converter keeps these lines inside the code block, so a "# ..." line after them is code, not
    // the page's first level-one heading.
    [Theory]
    [InlineData("````\n```\n# Inside\n```\n````\n\n# Real\n")]
    [InlineData("```\n```bash\n# Inside\n```\n\n# Real\n")]
    public void A_hash_line_inside_a_fence_that_holds_another_fence_line_is_not_the_title(string markdown)
    {
        Assert.Contains("<pre><code>", new MarkdownConverter().ToBody(markdown, h => h, s => s));

        Assert.Equal("Real", MirrorPage.TitleOf(markdown, "fallback"));
    }
}
