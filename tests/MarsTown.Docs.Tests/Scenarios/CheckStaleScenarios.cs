using MarsTown.Docs.Tests.Harness;

namespace MarsTown.Docs.Tests.Scenarios;

/// <summary>Spec 001 User Story 3: the check names a stale HTML page, judged by the recorded hash (FR-008, FR-010).</summary>
public sealed class CheckStaleScenarios
{
    private const string StaleColors = "FAIL style-guide/colors.md: HTML is stale: its Markdown changed (run: docs-mirror generate)";

    private static StepRunner GeneratedStyleGuide(FixtureFolder folder)
    {
        folder.Write("style-guide/index.md", "# Style guide\n\nSee [colors](colors.md).\n");
        folder.Write("style-guide/colors.md", "# Colors\n\nRust red.\n");
        var steps = new StepRunner(folder);
        steps.Generate();
        return steps;
    }

    [Fact]
    public void US3_sc1_editing_style_guide_colors_fails_the_check_and_names_it_as_stale()
    {
        using var folder = new FixtureFolder();
        var steps = GeneratedStyleGuide(folder);

        steps.Edit("style-guide/colors.md", "# Colors\n\nDust orange.\n");

        ScenarioAssert.Output(1, [StaleColors], steps.Check());
    }

    [Fact]
    public void US3_sc2_after_that_failure_generate_rewrites_only_the_stale_page_and_check_passes()
    {
        using var folder = new FixtureFolder();
        var steps = GeneratedStyleGuide(folder);
        steps.Edit("style-guide/colors.md", "# Colors\n\nDust orange.\n");
        ScenarioAssert.Output(1, [StaleColors], steps.Check());

        ScenarioAssert.Output(0, ["wrote html/style-guide/colors.html"], steps.Generate());

        ScenarioAssert.Output(0, [], steps.Check());
    }

    [Fact]
    public void US3_sc3_when_nothing_changes_the_check_passes_and_names_nothing()
    {
        using var folder = new FixtureFolder();
        var steps = GeneratedStyleGuide(folder);

        ScenarioAssert.Output(0, [], steps.Check());
    }

    [Theory]
    [InlineData(1980)]
    [InlineData(2099)]
    public void US3_sc4_resetting_every_file_time_as_in_a_fresh_clone_gives_no_false_failure(int year)
    {
        using var folder = new FixtureFolder();
        var steps = GeneratedStyleGuide(folder);
        File.SetLastWriteTimeUtc(folder.FullPath("style-guide/colors.md"), new DateTime(2050, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        steps.TouchAllFilesTo(new DateTime(year, 6, 1, 0, 0, 0, DateTimeKind.Utc));

        ScenarioAssert.Output(0, [], steps.Check());
    }

    [Fact]
    public void A_markdown_edit_that_leaves_the_html_newer_is_still_stale()
    {
        using var folder = new FixtureFolder();
        var steps = GeneratedStyleGuide(folder);
        steps.Edit("style-guide/colors.md", "# Colors\n\nDust orange.\n");

        File.SetLastWriteTimeUtc(folder.FullPath("html/style-guide/colors.html"), new DateTime(2099, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        ScenarioAssert.Output(1, [StaleColors], steps.Check());
    }

    [Fact]
    public void A_mirror_page_without_a_hash_marker_counts_as_stale()
    {
        using var folder = new FixtureFolder();
        var steps = GeneratedStyleGuide(folder);

        folder.Write("html/style-guide/colors.html", "<html><body>hand written</body></html>");

        ScenarioAssert.Output(1, [StaleColors], steps.Check());
    }

    [Fact]
    public void Changing_only_line_endings_does_not_make_a_page_stale()
    {
        using var folder = new FixtureFolder();
        var steps = GeneratedStyleGuide(folder);

        steps.Edit("style-guide/colors.md", "# Colors\r\n\r\nRust red.\r\n");

        ScenarioAssert.Output(0, [], steps.Check());
    }

    [Fact]
    public void A_hand_edit_that_keeps_the_marker_is_not_reported_by_the_check()
    {
        // contracts/mirror-page-format.md: check compares the hash marker only; generate overwrites hand edits.
        using var folder = new FixtureFolder();
        var steps = GeneratedStyleGuide(folder);

        folder.Write("html/style-guide/colors.html", folder.Read("html/style-guide/colors.html").Replace("Rust red.", "Edited."));

        ScenarioAssert.Output(0, [], steps.Check());
    }
}
