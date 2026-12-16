using MarsTown.Docs.Tests.Harness;

namespace MarsTown.Docs.Tests.Scenarios;

/// <summary>Spec 001 User Story 2: the check names a missing HTML page, and orphaned HTML (FR-007, FR-009).</summary>
public sealed class CheckMissingScenarios
{
    private const string MissingNewPage = "FAIL wiki/new-page.md: no HTML page (run: docs-mirror generate)";

    private static StepRunner GeneratedWiki(FixtureFolder folder)
    {
        folder.Write("wiki/index.md", "# Wiki\n");
        var steps = new StepRunner(folder);
        steps.Generate();
        return steps;
    }

    [Fact]
    public void US2_sc1_adding_wiki_new_page_without_generating_fails_and_names_it_as_having_no_html()
    {
        using var folder = new FixtureFolder();
        var steps = GeneratedWiki(folder);

        steps.Add("wiki/new-page.md", "# New\n");

        ScenarioAssert.Output(1, [MissingNewPage], steps.Check());
    }

    [Fact]
    public void US2_sc2_after_that_failure_generate_then_check_passes()
    {
        using var folder = new FixtureFolder();
        var steps = GeneratedWiki(folder);
        steps.Add("wiki/new-page.md", "# New\n");
        ScenarioAssert.Output(1, [MissingNewPage], steps.Check());

        steps.Generate();

        ScenarioAssert.Output(0, [], steps.Check());
    }

    [Fact]
    public void US2_sc3_an_html_page_whose_markdown_was_removed_fails_and_is_named_as_orphaned()
    {
        using var folder = new FixtureFolder();
        var steps = GeneratedWiki(folder);
        steps.Add("wiki/old.md", "# Old\n");
        steps.Generate();

        steps.Remove("wiki/old.md");

        ScenarioAssert.Output(
            1,
            ["FAIL wiki/old.md: HTML page has no Markdown file (run: docs-mirror generate)"],
            steps.Check());
    }

    [Fact]
    public void Every_problem_is_named_one_per_line_ordered_by_tree_then_path()
    {
        using var folder = new FixtureFolder();
        var steps = GeneratedWiki(folder);
        steps.Add("wiki/zebra.md", "z");
        steps.Add("wiki/Alpha Page.md", "a");
        steps.Add("style-guide/map.md", "m");
        folder.Write("html/style-guide/gone.html", "<html></html>");

        ScenarioAssert.Output(
            1,
            [
                "FAIL style-guide/gone.md: HTML page has no Markdown file (run: docs-mirror generate)",
                "FAIL style-guide/map.md: no HTML page (run: docs-mirror generate)",
                "FAIL wiki/Alpha Page.md: no HTML page (run: docs-mirror generate)",
                "FAIL wiki/zebra.md: no HTML page (run: docs-mirror generate)",
            ],
            steps.Check());
    }

    [Fact]
    public void Non_markdown_files_in_a_tree_and_non_html_files_in_the_mirror_are_not_reported()
    {
        using var folder = new FixtureFolder();
        var steps = GeneratedWiki(folder);
        steps.Add("wiki/picture.png", "png");
        folder.Write("html/wiki/picture.png", "png");
        steps.Add("lessons/notes.md", "# Notes\n");

        ScenarioAssert.Output(0, [], steps.Check());
    }
}
