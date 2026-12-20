namespace MarsTown.Docs.Tests.Floyd;

public sealed class EmphasisTests
{
    [Fact]
    public void Strong_text_inside_emphasis_does_not_close_the_emphasis()
    {
        var body = new MarkdownConverter().ToBody("*a **b** c*", href => href, src => src);

        Assert.Equal("<p><em>a <strong>b</strong> c</em></p>\n", body);
    }

    [Fact]
    public void Strong_and_emphasis_together_pair_the_inner_emphasis()
    {
        var body = new MarkdownConverter().ToBody("***bold and italic***", href => href, src => src);

        Assert.Equal("<p><strong><em>bold and italic</em></strong></p>\n", body);
    }
}
