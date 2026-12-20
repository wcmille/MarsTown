using MarsTown.Colony.Tests.Harness;

namespace MarsTown.Colony.Tests.Scenarios;

/// <summary>US5: open any project folder.</summary>
public sealed class Us5OpenFolderTests
{
    [Fact]
    public void A_folder_with_specs_and_no_agent_files_gives_buildings_and_the_singletons_and_no_houses() =>
        ScenarioRunner.Run("us5-no-agent-files");

    [Fact]
    public void A_folder_without_specs_is_refused_with_a_clear_message()
    {
        using var fixture = new ColonyFixture(git: true);
        fixture.WriteFile("docs/readme.md", "not a project\n");

        var error = Assert.Throws<NoSpecsException>(() => ColonyOpener.Open(fixture.Folder, store: null));

        Assert.Contains("no specs/ directory found", error.Message);
        Assert.Equal(fixture.Folder, error.Folder);
    }

    [Fact]
    public void A_folder_that_is_not_a_git_repository_gives_buildings_and_houses_and_a_warning() =>
        ScenarioRunner.Run("us5-not-git");

    [Fact]
    public void A_store_from_a_newer_template_version_is_unreadable_and_the_files_still_give_the_colony() =>
        ScenarioRunner.Run("us5-store-newer-version");

    [Fact]
    public void Opening_with_an_unreadable_store_skips_status_sync_and_reports_the_warning()
    {
        using var fixture = new ColonyFixture(git: true);
        fixture.WriteFile("specs/001-a/spec.md", "# Feature Specification: A\n\n**Status**: Draft\n");
        var clock = new Store.Tests.Harness.TestClock();
        var store = new FakeStore(clock) { State = Sources.StoreState.Unreadable };

        var colony = ColonyOpener.Open(fixture.Folder, store, store, clock);

        Assert.Empty(store.Reports);
        Assert.Contains(colony.Warnings, w => w.Code == "store-unreadable");
    }
}
