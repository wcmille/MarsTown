namespace MarsTown.Docs.Tests;

public sealed class PagePathTests
{
    private static readonly string Docs = Path.Combine("C:", "docs");

    [Fact]
    public void Wiki_a_b_md_maps_to_html_wiki_a_b_html()
    {
        var page = new PageId("wiki", PagePath.FromSourceFile("a/b.md")!);

        Assert.Equal("a/b", page.Path.Value);
        Assert.Equal("wiki/a/b.md", page.SourceName);
        Assert.Equal("html/wiki/a/b.html", page.MirrorName);
        Assert.Equal(Path.Combine(Docs, "wiki", "a", "b.md"), page.SourceFile(Docs));
        Assert.Equal(Path.Combine(Docs, "html", "wiki", "a", "b.html"), page.MirrorFile(Docs));
    }

    [Fact]
    public void Windows_separators_give_the_same_page()
    {
        Assert.Equal(PagePath.FromSourceFile("a/b.md"), PagePath.FromSourceFile(@"a\b.md"));
    }

    [Theory]
    [InlineData("My Page.md", "My Page")]
    [InlineData("Colors/Deep Red.md", "Colors/Deep Red")]
    [InlineData("one/two/three/four/five.md", "one/two/three/four/five")]
    [InlineData("README.MD", "README")]
    public void Names_with_spaces_capitals_and_deep_nesting_are_kept(string file, string expected)
    {
        Assert.Equal(expected, PagePath.FromSourceFile(file)!.Value);
    }

    [Theory]
    [InlineData("image.png")]
    [InlineData("notes.txt")]
    [InlineData("a/page.html")]
    [InlineData("markdown")]
    public void Non_markdown_files_are_not_pages(string file)
    {
        Assert.Null(PagePath.FromSourceFile(file));
    }

    [Fact]
    public void A_mirror_file_maps_back_to_its_page()
    {
        Assert.Equal(new PagePath("Colors/Deep Red"), PagePath.FromMirrorFile(@"Colors\Deep Red.html"));
        Assert.Null(PagePath.FromMirrorFile("style.css"));
    }
}
