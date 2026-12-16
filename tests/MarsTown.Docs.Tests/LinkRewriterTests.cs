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

    [Theory]
    [InlineData("index", "../other/pic.png", "../../other/pic.png", "other/pic.png")]
    [InlineData("index", "pic.png", "../../wiki/pic.png", "wiki/pic.png")]
    [InlineData("index", "./img/a%20b.png", "../../wiki/img/a%20b.png", "wiki/img/a b.png")]
    [InlineData("guides/setup", "../../mockups/2026-12-16/map.png", "../../../mockups/2026-12-16/map.png", "mockups/2026-12-16/map.png")]
    [InlineData("guides/setup", "img/p.png", "../../../wiki/guides/img/p.png", "wiki/guides/img/p.png")]
    [InlineData("index", "../../outside.png", "../../../outside.png", "../outside.png")]
    public void FR017_an_image_path_is_rewritten_to_reach_the_same_file_from_the_mirror_page(
        string page, string src, string expected, string docsRelativeFile)
    {
        var asked = new List<string>();
        var rewriter = new LinkRewriter(Page("wiki", page), Pages, file =>
        {
            asked.Add(file);
            return true;
        });

        Assert.Equal(expected, rewriter.RewriteImage(src));
        Assert.Equal([docsRelativeFile], asked);
        Assert.Empty(rewriter.Warnings);
    }

    [Theory]
    [InlineData("https://example.com/pic.png")]
    [InlineData("/pic.png")]
    [InlineData("data:image/png;base64,AAAA")]
    public void FR017_an_absolute_image_path_is_unchanged_and_not_checked(string src)
    {
        var rewriter = new LinkRewriter(Page("wiki", "index"), Pages, _ => throw new InvalidOperationException("checked"));

        Assert.Equal(src, rewriter.RewriteImage(src));
        Assert.Empty(rewriter.Warnings);
    }

    [Fact]
    public void FR017_a_missing_image_file_is_rewritten_and_reported_as_a_warning()
    {
        var rewriter = new LinkRewriter(Page("wiki", "index"), Pages, _ => false);

        Assert.Equal("../../wiki/gone.png", rewriter.RewriteImage("gone.png"));
        var warning = Assert.Single(rewriter.Warnings);
        Assert.Equal("WARN wiki/index.md: image file not found: gone.png", warning.Line);
    }
}
