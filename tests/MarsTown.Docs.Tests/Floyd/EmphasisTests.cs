namespace MarsTown.Docs.Tests.Floyd;

public sealed class EmphasisTests
{
    [Fact]
    public void Strong_text_inside_emphasis_does_not_close_the_emphasis()
    {
        var body = new MarkdownConverter().ToBody("*a **b** c*", href => href, src => src);

        Assert.Equal("<p><em>a <strong>b</strong> c</em></p>\n", body);
    }
}
