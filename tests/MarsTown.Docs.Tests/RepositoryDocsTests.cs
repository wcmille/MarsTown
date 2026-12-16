using System.Text.RegularExpressions;

namespace MarsTown.Docs.Tests;

/// <summary>Spec 001 User Story 4: the skeleton trees in the repository's own docs folder (FR-001 to FR-003, FR-012, FR-015).</summary>
public sealed partial class RepositoryDocsTests
{
    private static readonly string Docs = Path.Combine(RepositoryRoot(), "docs");

    public static TheoryData<string> Trees => new(DocsFolder.Trees);

    [Theory]
    [MemberData(nameof(Trees))]
    public void US4_sc1_each_tree_has_an_index_that_links_to_every_other_page_of_the_tree(string tree)
    {
        var pages = DocsFolder.Pages(Docs).Where(p => p.Tree == tree).ToList();
        var index = new PageId(tree, new PagePath("index"));
        Assert.Contains(index, pages);
        Assert.True(pages.Count > 1, $"{tree} has only an index");

        var linked = new HashSet<PageId>();
        var rewriter = new LinkRewriter(index, DocsFolder.Pages(Docs).ToHashSet());
        foreach (Match link in MarkdownLink().Matches(File.ReadAllText(index.SourceFile(Docs))))
        {
            var target = link.Groups[1].Value;
            rewriter.Rewrite(target);
            linked.UnionWith(pages.Where(p => $"{p.Path.Value}.md" == target));
        }

        Assert.Empty(rewriter.Warnings);
        Assert.Equal(pages.Where(p => p != index).Select(p => p.SourceName), linked.Select(p => p.SourceName).Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("style-guide", "map")]
    [InlineData("style-guide", "buildings")]
    [InlineData("style-guide", "agents")]
    [InlineData("style-guide", "farm")]
    [InlineData("style-guide", "aliens")]
    [InlineData("style-guide", "trash")]
    [InlineData("wiki", "overview")]
    [InlineData("wiki", "how-to-use")]
    public void US4_sc3_each_topic_has_a_named_placeholder_page(string tree, string page)
    {
        Assert.Contains(new PageId(tree, new PagePath(page)), DocsFolder.Pages(Docs));
    }

    [Fact]
    public void FR003_every_page_has_a_level_one_heading_and_a_one_line_purpose()
    {
        var pages = DocsFolder.Pages(Docs);
        Assert.NotEmpty(pages);
        foreach (var page in pages)
        {
            var lines = File.ReadAllLines(page.SourceFile(Docs)).Where(l => l.Trim().Length > 0).ToList();
            Assert.True(lines.Count >= 2, $"{page.SourceName} has no heading and purpose");
            Assert.StartsWith("# ", lines[0]);
            Assert.False(lines[1].StartsWith('#'), $"{page.SourceName}: the line after the heading is not a purpose statement");
        }
    }

    [Fact]
    public void FR002_the_style_guide_index_states_it_is_the_definitive_description_of_the_look()
    {
        var index = File.ReadAllText(Path.Combine(Docs, "style-guide", "index.md"));

        Assert.Contains("definitive description of the look", index, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void FR002_the_wiki_index_says_it_explains_what_the_game_is_and_does_for_readers_on_github()
    {
        var index = File.ReadAllText(Path.Combine(Docs, "wiki", "index.md"));

        Assert.Contains("what MarsTown is and what it does", index, StringComparison.Ordinal);
        Assert.Contains("GitHub", index, StringComparison.Ordinal);
    }

    [Fact]
    public void FR015_skeleton_pages_use_american_spelling()
    {
        foreach (var page in DocsFolder.Pages(Docs))
        {
            var text = File.ReadAllText(page.SourceFile(Docs));
            Assert.DoesNotMatch(BritishSpelling(), text);
        }
    }

    [Fact]
    public void US4_sc2_FR012_the_committed_mirror_of_the_real_docs_folder_passes_the_check()
    {
        var result = new MirrorChecker().Check(Docs);

        Assert.True(result.Passed, string.Join("\n", result.Lines));
    }

    private static string RepositoryRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "MarsTown.sln")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("MarsTown.sln not found above the test output folder");
    }

    [GeneratedRegex(@"\]\(([^)#]+)(?:#[^)]*)?\)")]
    private static partial Regex MarkdownLink();

    [GeneratedRegex(@"(?i)\b(colour|behaviour|centre|organis|favourite|honour|labour|grey|metre|theatre|analys(e|ing)\b|licence)")]
    private static partial Regex BritishSpelling();
}
