namespace MarsTown.Docs.Tests.Floyd;

public sealed class FenceTests
{
    [Fact]
    public void Four_backtick_fence_is_not_closed_by_three_backticks()
    {
        var markdown = "````\ninner\n```\nstill inside\n````\n";
        var body = new MarkdownConverter().ToBody(markdown, href => href, src => src);

        Assert.Equal("<pre><code>inner\n```\nstill inside</code></pre>\n", body);
    }
}
