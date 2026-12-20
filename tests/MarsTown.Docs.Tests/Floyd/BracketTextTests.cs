namespace MarsTown.Docs.Tests.Floyd;

public sealed class BracketTextTests
{
    [Fact]
    public void Bracketed_text_before_a_link_is_not_swallowed_into_the_link()
    {
        var body = new MarkdownConverter().ToBody("[TODO] see [spec](spec.md)", href => href, src => src);

        Assert.Equal("<p>[TODO] see <a href=\"spec.md\">spec</a></p>\n", body);
    }

    [Fact]
    public void Image_inside_a_link_does_not_end_the_link_early()
    {
        var body = new MarkdownConverter().ToBody("[![alt](img.png)](page.md)", href => href, src => src);

        Assert.Equal("<p><a href=\"page.md\"><img src=\"img.png\" alt=\"alt\"></a></p>\n", body);
    }

    [Fact]
    public void Link_url_with_balanced_parentheses_is_not_truncated()
    {
        var body = new MarkdownConverter().ToBody("[Foo](https://example.com/a_(b))", href => href, src => src);

        Assert.Equal("<p><a href=\"https://example.com/a_(b)\">Foo</a></p>\n", body);
    }

    [Fact]
    public void Image_path_with_balanced_parentheses_is_not_truncated()
    {
        var body = new MarkdownConverter().ToBody("![alt](img_(1).png)", href => href, src => src);

        Assert.Equal("<p><img src=\"img_(1).png\" alt=\"alt\"></p>\n", body);
    }
}
