namespace MarsTown.Docs.Tests.Bva;

public sealed class CodeSpanInEmphasisTests
{
    // Boundary: the emphasis closer search meets a '*' that lies inside an inline code span. A code span's text is
    // literal, so that '*' must not close the emphasis and the code span must survive intact.
    [Fact]
    public void A_star_inside_a_code_span_does_not_close_the_surrounding_emphasis()
    {
        var body = new MarkdownConverter().ToBody("*see `a*b` now*", href => href, src => src);

        Assert.Equal("<p><em>see <code>a*b</code> now</em></p>\n", body);
    }
}
