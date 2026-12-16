using MarsTown.Docs.Tests.Harness;

namespace MarsTown.Docs.Tests.Scenarios;

/// <summary>Spec 001 User Story 1 (regenerate the HTML after editing a page) and the generator requirements.</summary>
public sealed class GenerateScenarios
{
    private static readonly DateTime LongAgo = new(2001, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private static FixtureFolder TwoPageWiki() => new(new Dictionary<string, string>
    {
        ["wiki/index.md"] = "# Wiki\n\nSee [setup](guides/setup.md).\n",
        ["wiki/guides/setup.md"] = "# Setup\n\nInstall it.\n",
    });

    [Fact]
    public void US1_sc1_two_page_wiki_with_a_nested_page_and_no_html_gives_two_pages_at_matching_paths_and_check_passes()
    {
        using var folder = TwoPageWiki();
        var steps = new StepRunner(folder);

        ScenarioAssert.Output(0, ["wrote html/wiki/guides/setup.html", "wrote html/wiki/index.html"], steps.Generate());

        Assert.Equal(
            ["html/wiki/guides/setup.html", "html/wiki/index.html", "wiki/guides/setup.md", "wiki/index.md"],
            folder.Files());
        Assert.Contains("<h1>Setup</h1>", folder.Read("html/wiki/guides/setup.html"));
        ScenarioAssert.Output(0, [], steps.Check());
    }

    [Fact]
    public void US1_sc2_editing_one_page_changes_only_its_html_page_and_check_passes()
    {
        using var folder = TwoPageWiki();
        var steps = new StepRunner(folder);
        steps.Generate();
        var otherBefore = folder.ReadBytes("html/wiki/guides/setup.html");

        steps.Edit("wiki/index.md", "# Wiki\n\nNew text.\n");

        ScenarioAssert.Output(0, ["wrote html/wiki/index.html"], steps.Generate());
        Assert.Contains("<p>New text.</p>", folder.Read("html/wiki/index.html"));
        Assert.Equal(otherBefore, folder.ReadBytes("html/wiki/guides/setup.html"));
        ScenarioAssert.Output(0, [], steps.Check());
    }

    [Fact]
    public void US1_sc3_a_link_to_another_page_of_the_tree_points_to_its_html_page()
    {
        using var folder = TwoPageWiki();
        var steps = new StepRunner(folder);

        steps.Generate();

        Assert.Contains("<a href=\"guides/setup.html\">setup</a>", folder.Read("html/wiki/index.html"));
    }

    [Fact]
    public void FR005_generating_twice_on_unchanged_markdown_gives_the_same_bytes_and_writes_nothing()
    {
        using var folder = TwoPageWiki();
        var steps = new StepRunner(folder);
        steps.Generate();
        var first = folder.ReadBytes("html/wiki/index.html");

        ScenarioAssert.Output(0, [], steps.Generate());

        Assert.Equal(first, folder.ReadBytes("html/wiki/index.html"));
    }

    [Fact]
    public void FR006_an_unchanged_page_is_not_rewritten_and_the_result_matches_a_full_rebuild()
    {
        using var folder = TwoPageWiki();
        var steps = new StepRunner(folder);
        steps.Generate();
        File.SetLastWriteTimeUtc(folder.FullPath("html/wiki/guides/setup.html"), LongAgo);

        steps.Edit("wiki/index.md", "# Wiki\n\nChanged.\n");
        steps.Generate();

        Assert.Equal(LongAgo, File.GetLastWriteTimeUtc(folder.FullPath("html/wiki/guides/setup.html")));
        using var rebuilt = new FixtureFolder(new Dictionary<string, string>
        {
            ["wiki/index.md"] = folder.Read("wiki/index.md"),
            ["wiki/guides/setup.md"] = folder.Read("wiki/guides/setup.md"),
        });
        new StepRunner(rebuilt).Generate();
        foreach (var page in new[] { "html/wiki/index.html", "html/wiki/guides/setup.html" })
        {
            Assert.Equal(rebuilt.ReadBytes(page), folder.ReadBytes(page));
        }
    }

    [Fact]
    public void Edge_an_empty_tree_gives_no_pages_and_check_passes()
    {
        using var folder = new FixtureFolder();
        Directory.CreateDirectory(folder.FullPath("wiki"));
        Directory.CreateDirectory(folder.FullPath("style-guide"));
        var steps = new StepRunner(folder);

        ScenarioAssert.Output(0, [], steps.Generate());

        Assert.Empty(folder.Files());
        ScenarioAssert.Output(0, [], steps.Check());
    }

    [Fact]
    public void Edge_an_empty_markdown_file_still_gets_an_html_page()
    {
        using var folder = new FixtureFolder(new Dictionary<string, string> { ["wiki/empty.md"] = string.Empty });
        var steps = new StepRunner(folder);

        ScenarioAssert.Output(0, ["wrote html/wiki/empty.html"], steps.Generate());

        Assert.Contains("<title>empty</title>", folder.Read("html/wiki/empty.html"));
        ScenarioAssert.Output(0, [], steps.Check());
    }

    [Fact]
    public void Edge_deep_nesting_spaces_and_capitals_keep_the_same_relative_path()
    {
        using var folder = new FixtureFolder(new Dictionary<string, string>
        {
            ["style-guide/a/b/c/Deep Page.md"] = "# Deep\n",
        });

        ScenarioAssert.Output(0, ["wrote html/style-guide/a/b/c/Deep Page.html"], new StepRunner(folder).Generate());

        Assert.True(folder.Exists("html/style-guide/a/b/c/Deep Page.html"));
    }

    [Fact]
    public void Edge_non_markdown_files_and_folders_that_are_not_trees_are_not_mirrored()
    {
        using var folder = new FixtureFolder(new Dictionary<string, string>
        {
            ["wiki/index.md"] = "# Wiki\n",
            ["wiki/picture.png"] = "not really a picture",
            ["lessons/notes.md"] = "# Notes\n",
            ["README.md"] = "# Docs\n",
        });
        var steps = new StepRunner(folder);

        ScenarioAssert.Output(0, ["wrote html/wiki/index.html"], steps.Generate());

        Assert.Equal(
            ["README.md", "html/wiki/index.html", "lessons/notes.md", "wiki/index.md", "wiki/picture.png"],
            folder.Files());
        ScenarioAssert.Output(0, [], steps.Check());
    }

    [Fact]
    public void Edge_a_hand_edited_html_page_is_overwritten_by_the_next_generate()
    {
        using var folder = TwoPageWiki();
        var steps = new StepRunner(folder);
        steps.Generate();
        var generated = folder.ReadBytes("html/wiki/index.html");

        folder.Write("html/wiki/index.html", folder.Read("html/wiki/index.html").Replace("Wiki", "Hand edit"));

        ScenarioAssert.Output(0, ["wrote html/wiki/index.html"], steps.Generate());
        Assert.Equal(generated, folder.ReadBytes("html/wiki/index.html"));
    }

    [Fact]
    public void PlanA10_generate_deletes_an_orphaned_mirror_page()
    {
        using var folder = TwoPageWiki();
        var steps = new StepRunner(folder);
        steps.Add("wiki/old.md", "# Old\n");
        steps.Generate();

        steps.Remove("wiki/old.md");

        ScenarioAssert.Output(0, ["removed html/wiki/old.html"], steps.Generate());
        Assert.False(folder.Exists("html/wiki/old.html"));
        ScenarioAssert.Output(0, [], steps.Check());
    }

    [Fact]
    public void PlanA4_a_link_to_a_missing_page_is_a_warning_and_generate_still_succeeds()
    {
        using var folder = new FixtureFolder(new Dictionary<string, string>
        {
            ["wiki/index.md"] = "# Wiki\n\nSee [nowhere](nowhere.md).\n",
        });
        var steps = new StepRunner(folder);

        ScenarioAssert.Output(
            0,
            ["wrote html/wiki/index.html", "WARN wiki/index.md: link to a missing page: nowhere.md"],
            steps.Generate());
        ScenarioAssert.Output(0, [], steps.Check());
    }

    [Fact]
    public void FR017_an_image_renders_as_img_with_its_alt_text_and_a_src_that_reaches_the_same_file_from_the_mirror()
    {
        using var folder = new FixtureFolder(new Dictionary<string, string>
        {
            ["wiki/index.md"] = "# Wiki\n\n![The map](../other/pic.png)\n",
            ["other/pic.png"] = "not really a picture",
        });
        var steps = new StepRunner(folder);

        ScenarioAssert.Output(0, ["wrote html/wiki/index.html"], steps.Generate());

        Assert.Contains("<p><img src=\"../../other/pic.png\" alt=\"The map\"></p>", folder.Read("html/wiki/index.html"));
        Assert.True(File.Exists(Path.Combine(Path.GetDirectoryName(folder.FullPath("html/wiki/index.html"))!, "../../other/pic.png")));
        Assert.Equal(["html/wiki/index.html", "other/pic.png", "wiki/index.md"], folder.Files());
        ScenarioAssert.Output(0, [], steps.Check());
    }

    [Fact]
    public void FR017_a_missing_image_file_is_a_warning_and_generate_and_check_still_succeed()
    {
        using var folder = new FixtureFolder(new Dictionary<string, string>
        {
            ["wiki/index.md"] = "# Wiki\n\n![Gone](gone.png)\n",
        });
        var steps = new StepRunner(folder);

        ScenarioAssert.Output(
            0,
            ["wrote html/wiki/index.html", "WARN wiki/index.md: image file not found: gone.png"],
            steps.Generate());
        Assert.Contains("<img src=\"../../wiki/gone.png\" alt=\"Gone\">", folder.Read("html/wiki/index.html"));
        ScenarioAssert.Output(0, [], steps.Check());
    }

    [Fact]
    public void FR017_a_page_without_an_image_is_unchanged_byte_for_byte()
    {
        using var folder = new FixtureFolder(new Dictionary<string, string>
        {
            ["wiki/index.md"] = "# Wiki\n\nWow! See [setup](setup.md)! And ![draft] stays.\n",
            ["wiki/setup.md"] = "# Setup\n",
        });

        new StepRunner(folder).Generate();

        Assert.Equal(
            "<!DOCTYPE html>\n<html lang=\"en\">\n<head>\n<meta charset=\"utf-8\">\n" +
            "<meta name=\"marstown-source-sha256\" content=\"" + SourceHash.Of(folder.Read("wiki/index.md")) + "\">\n" +
            "<title>Wiki</title>\n<style>\n" +
            "body { font-family: \"Segoe UI\", sans-serif; max-width: 48em; margin: 2em auto; padding: 0 1em; line-height: 1.5; color: #222; }\n" +
            "code, pre { font-family: Consolas, monospace; background: #f4f4f4; }\n" +
            "pre { padding: 0.5em; overflow-x: auto; }\n" +
            "</style>\n</head>\n<body>\n" +
            "<h1>Wiki</h1>\n<p>Wow! See <a href=\"setup.html\">setup</a>! And ![draft] stays.</p>\n" +
            "</body>\n</html>\n",
            folder.Read("html/wiki/index.html"));
    }

    [Fact]
    public void Mirror_page_is_utf8_without_bom_with_lf_line_endings()
    {
        using var folder = new FixtureFolder(new Dictionary<string, string> { ["wiki/index.md"] = "# Wiki\r\n\r\nMars — red.\r\n" });

        new StepRunner(folder).Generate();

        var bytes = folder.ReadBytes("html/wiki/index.html");
        Assert.NotEqual(0xEF, bytes[0]);
        Assert.DoesNotContain((byte)'\r', bytes);
        Assert.Contains("<p>Mars — red.</p>", System.Text.Encoding.UTF8.GetString(bytes));
    }
}
