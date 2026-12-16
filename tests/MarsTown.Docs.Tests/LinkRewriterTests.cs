namespace MarsTown.Docs.Tests;

public sealed class LinkRewriterTests
{
    private static readonly HashSet<PageId> Pages =
    [
        Page("wiki", "index"),
        Page("wiki", "overview"),
        Page("wiki", "guides/setup"),
        Page("wiki", "My Page"),
        Page("style-guide", "map"),
    ];

    private static PageId Page(string tree, string path) => new(tree, new PagePath(path));

    [Theory]
    [InlineData("overview.md", "overview.html")]
    [InlineData("guides/setup.md#install", "guides/setup.html#install")]
    [InlineData("./overview.md", "./overview.html")]
    [InlineData("My%20Page.md", "My%20Page.html")]
    [InlineData("../style-guide/map.md", "../style-guide/map.html")]
    public void A_link_to_a_markdown_page_points_to_its_html_page(string href, string expected)
    {
        var rewriter = new LinkRewriter(Page("wiki", "index"), Pages);

        Assert.Equal(expected, rewriter.Rewrite(href));
        Assert.Empty(rewriter.Warnings);
    }

    [Fact]
    public void A_link_from_a_nested_page_resolves_against_its_folder()
    {
        var rewriter = new LinkRewriter(Page("wiki", "guides/setup"), Pages);

        Assert.Equal("../index.html", rewriter.Rewrite("../index.md"));
        Assert.Empty(rewriter.Warnings);
    }

    [Theory]
    [InlineData("https://example.com/page.md")]
    [InlineData("mailto:someone@example.com")]
    [InlineData("#top")]
    [InlineData("/wiki/index.md")]
    [InlineData("picture.png")]
    [InlineData("other.html")]
    public void Absolute_anchor_only_and_non_markdown_links_are_unchanged(string href)
    {
        var rewriter = new LinkRewriter(Page("wiki", "index"), Pages);

        Assert.Equal(href, rewriter.Rewrite(href));
        Assert.Empty(rewriter.Warnings);
    }

    [Theory]
    [InlineData("missing.md", "missing.html")]
    [InlineData("guides/missing.md#x", "guides/missing.html#x")]
    [InlineData("../lessons/notes.md", "../lessons/notes.html")]
    [InlineData("../../README.md", "../../README.html")]
    public void A_link_to_a_missing_page_is_rewritten_and_reported_as_a_warning(string href, string expected)
    {
        var rewriter = new LinkRewriter(Page("wiki", "index"), Pages);

        Assert.Equal(expected, rewriter.Rewrite(href));
        var warning = Assert.Single(rewriter.Warnings);
        Assert.Equal(new LinkWarning(Page("wiki", "index"), href), warning);
        Assert.Equal($"WARN wiki/index.md: link to a missing page: {href}", warning.Line);
    }
}
