namespace MarsTown.Docs.Tests.Floyd;

public sealed class BracketTextTests
{
    [Fact]
    public void Bracketed_text_before_a_link_is_not_swallowed_into_the_link()
    {
        var body = new MarkdownConverter().ToBody("[TODO] see [spec](spec.md)", href => href, src => src);

        Assert.Equal("<p>[TODO] see <a href=\"spec.md\">spec</a></p>\n", body);
    }
}
