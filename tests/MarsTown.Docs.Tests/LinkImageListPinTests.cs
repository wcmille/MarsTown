namespace MarsTown.Docs.Tests;

/// <summary>
/// Pins how links and images find their text and target, and how bullet and numbered lines group into lists, so the
/// link and image readers can share their bracket search and the two list cases can share their line reading.
/// </summary>
public sealed class LinkImageListPinTests
{
    private static string Body(string markdown) => new MarkdownConverter().ToBody(markdown, href => "H:" + href, src => "S:" + src);

    [Theory]
    [InlineData("[a](b)", "<p><a href=\"H:b\">a</a></p>\n")]
    [InlineData("[ a ](  spaced  ) tail", "<p><a href=\"H:spaced\"> a </a> tail</p>\n")]
    [InlineData("[a [b] c](x (y) z)!", "<p><a href=\"H:x (y) z\">a [b] c</a>!</p>\n")]
    [InlineData("[a *b*](q\"r)", "<p><a href=\"H:q&quot;r\">a <em>b</em></a></p>\n")]
    [InlineData("[a](b", "<p>[a](b</p>\n")]
    [InlineData("[a] (b)", "<p>[a] (b)</p>\n")]
    [InlineData("[a [b](c)", "<p>[a <a href=\"H:c\">b</a></p>\n")]
    [InlineData("[](e)", "<p><a href=\"H:e\"></a></p>\n")]
    [InlineData("![a](b)", "<p><img src=\"S:b\" alt=\"a\"></p>\n")]
    [InlineData("![ a *b* ](  p q  ).", "<p><img src=\"S:p q\" alt=\" a *b* \">.</p>\n")]
    [InlineData("![a [b] c](x (y) z)", "<p><img src=\"S:x (y) z\" alt=\"a [b] c\"></p>\n")]
    [InlineData("![a](b", "<p>![a](b</p>\n")]
    [InlineData("![a] (b)", "<p>![a] (b)</p>\n")]
    [InlineData("![a [b](c)", "<p>![a <a href=\"H:c\">b</a></p>\n")]
    [InlineData("![](e)", "<p><img src=\"S:e\" alt=\"\"></p>\n")]
    [InlineData("!", "<p>!</p>\n")]
    [InlineData("[", "<p>[</p>\n")]
    public void Links_and_images_find_their_text_and_target_the_same_way(string markdown, string html)
    {
        Assert.Equal(html, Body(markdown));
    }

    [Theory]
    [InlineData("- a\n* b\n+ c", "<ul>\n<li>a</li>\n<li>b</li>\n<li>c</li>\n</ul>\n")]
    [InlineData("1. a\n2) b\n  10.\tc  ", "<ol>\n<li>a</li>\n<li>b</li>\n<li>c</li>\n</ol>\n")]
    [InlineData("- a\n1. b\n- c", "<ul>\n<li>a</li>\n</ul>\n<ol>\n<li>b</li>\n</ol>\n<ul>\n<li>c</li>\n</ul>\n")]
    [InlineData("- a\n  more *x*\n\n2. b\nnext", "<ul>\n<li>a\nmore <em>x</em></li>\n</ul>\n<ol>\n<li>b\nnext</li>\n</ol>\n")]
    [InlineData("-a\n1.b", "<p>-a\n1.b</p>\n")]
    [InlineData("text\n- a", "<p>text</p>\n<ul>\n<li>a</li>\n</ul>\n")]
    [InlineData("- 1. a\n1. - b", "<ul>\n<li>1. a</li>\n</ul>\n<ol>\n<li>- b</li>\n</ol>\n")]
    public void Bullet_and_numbered_lines_group_into_their_own_lists(string markdown, string html)
    {
        Assert.Equal(html, Body(markdown));
    }
}
