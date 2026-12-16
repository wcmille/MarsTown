namespace MarsTown.Docs.Tests;

public sealed class MarkdownConverterTests
{
    private static string Body(string markdown) => new MarkdownConverter().ToBody(markdown, href => href, src => src);

    [Fact]
    public void FR017_an_image_becomes_an_img_with_its_alt_text_escaped_and_its_src_through_the_image_rewriter()
    {
        var body = new MarkdownConverter().ToBody(
            "Look: ![The <b>map</b> & key](../m/a b.png) here.",
            href => "HREF:" + href,
            src => "SRC:" + src);

        Assert.Equal("<p>Look: <img src=\"SRC:../m/a b.png\" alt=\"The &lt;b&gt;map&lt;/b&gt; &amp; key\"> here.</p>\n", body);
    }

    [Fact]
    public void FR017_an_exclamation_mark_that_does_not_start_an_image_stays_as_text()
    {
        Assert.Equal(
            "<p>Wow! See <a href=\"x.md\">x</a>! And ![draft] stays.</p>\n",
            Body("Wow! See [x](x.md)! And ![draft] stays."));
    }

    [Fact]
    public void Atx_headings_become_h1_to_h6()
    {
        Assert.Equal("<h1>Title</h1>\n<h3>Sub part</h3>\n", Body("# Title\n### Sub part"));
    }

    [Fact]
    public void A_hash_without_a_space_is_text_not_a_heading()
    {
        Assert.Equal("<p>#tag</p>\n", Body("#tag"));
    }

    [Fact]
    public void Lines_join_into_paragraphs_and_blank_lines_split_them()
    {
        Assert.Equal("<p>one\ntwo</p>\n<p>three</p>\n", Body("one\ntwo\n\nthree\n"));
    }

    [Fact]
    public void Crlf_input_gives_the_same_body_as_lf()
    {
        Assert.Equal(Body("# T\n\na\nb\n"), Body("# T\r\n\r\na\r\nb\r\n"));
    }

    [Fact]
    public void Bullet_lists_become_ul_and_numbered_lists_become_ol()
    {
        Assert.Equal(
            "<ul>\n<li>a</li>\n<li>b</li>\n</ul>\n<ol>\n<li>first</li>\n<li>second</li>\n</ol>\n",
            Body("- a\n* b\n\n1. first\n2. second"));
    }

    [Fact]
    public void A_list_item_continues_on_an_unmarked_next_line()
    {
        Assert.Equal("<ul>\n<li>a long\nitem</li>\n<li>b</li>\n</ul>\n", Body("- a long\n  item\n- b"));
    }

    [Fact]
    public void A_heading_right_after_a_paragraph_closes_it()
    {
        Assert.Equal("<p>text</p>\n<h2>Next</h2>\n<ul>\n<li>x</li>\n</ul>\n", Body("text\n## Next\n- x"));
    }

    [Fact]
    public void Emphasis_strong_and_inline_code_are_converted()
    {
        Assert.Equal(
            "<p>an <em>em</em>, a <strong>strong</strong> and <code>a*b*&lt;c&gt;</code></p>\n",
            Body("an *em*, a **strong** and `a*b*<c>`"));
    }

    [Fact]
    public void Unclosed_markers_stay_as_text()
    {
        Assert.Equal("<p>2 * 3 and **x and `y</p>\n", Body("2 * 3 and **x and `y"));
    }

    [Fact]
    public void Fenced_code_blocks_keep_their_text_escaped_and_unconverted()
    {
        Assert.Equal(
            "<pre><code>if (a &lt; b &amp;&amp; *c*)\n\n# not a heading</code></pre>\n<p>after</p>\n",
            Body("```csharp\nif (a < b && *c*)\n\n# not a heading\n```\nafter"));
    }

    [Fact]
    public void Links_are_converted_and_their_target_goes_through_the_rewriter()
    {
        var body = new MarkdownConverter().ToBody("see [the *map*](map.md#top).", href => href.Replace(".md", ".html"), src => src);

        Assert.Equal("<p>see <a href=\"map.html#top\">the <em>map</em></a>.</p>\n", body);
    }

    [Fact]
    public void A_bracket_that_is_not_a_link_stays_as_text()
    {
        Assert.Equal("<p>[draft] and [x](y</p>\n", Body("[draft] and [x](y"));
    }

    [Fact]
    public void A_table_passes_through_as_a_preformatted_block()
    {
        Assert.Equal(
            "<pre>| a | b |\n|---|---|\n| 1 | &lt;2&gt; |</pre>\n<p>end</p>\n",
            Body("| a | b |\n|---|---|\n| 1 | <2> |\nend"));
    }

    [Fact]
    public void Text_is_html_escaped()
    {
        Assert.Equal("<p>a &lt; b &amp; &quot;c&quot; &gt; d</p>\n", Body("a < b & \"c\" > d"));
    }

    [Fact]
    public void American_spelling_and_non_ascii_text_pass_through_unchanged()
    {
        Assert.Equal("<p>The color of the center — Mars.</p>\n", Body("The color of the center — Mars."));
    }

    [Fact]
    public void An_empty_file_gives_an_empty_body()
    {
        Assert.Equal(string.Empty, Body(string.Empty));
        Assert.Equal(string.Empty, Body("\n\n"));
    }

    [Fact]
    public void The_page_carries_the_hash_the_title_and_one_inline_style_block()
    {
        var page = MirrorPage.Render("Map & more", "abc123", "<p>x</p>\n");

        Assert.StartsWith("<!DOCTYPE html>\n", page);
        Assert.Contains("<meta charset=\"utf-8\">", page);
        Assert.Contains(SourceHash.Marker("abc123"), page);
        Assert.Contains("<title>Map &amp; more</title>", page);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(page, "<style>"));
        Assert.DoesNotContain("<link", page);
        Assert.DoesNotContain("\r", page);
        Assert.EndsWith("<body>\n<p>x</p>\n</body>\n</html>\n", page);
    }

    [Fact]
    public void An_empty_file_gives_a_valid_page_with_an_empty_body()
    {
        var page = MirrorPage.Render("empty", SourceHash.Of(string.Empty), Body(string.Empty));

        Assert.EndsWith("<body>\n</body>\n</html>\n", page);
        Assert.Equal(SourceHash.Of(string.Empty), SourceHash.ReadMarker(page));
    }

    [Theory]
    [InlineData("# The Map\n\ntext", "fallback", "The Map")]
    [InlineData("intro\n\n## Part\n\n# Late Title", "fallback", "Late Title")]
    [InlineData("## Only a subheading", "Deep Page", "Deep Page")]
    [InlineData("", "empty", "empty")]
    public void The_title_is_the_first_level_one_heading_else_the_file_name(string markdown, string fallback, string expected)
    {
        Assert.Equal(expected, MirrorPage.TitleOf(markdown, fallback));
    }
}
