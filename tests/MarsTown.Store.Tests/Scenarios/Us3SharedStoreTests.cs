using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Scenarios;

/// <summary>User Story 3 - One store per repository, shared by worktrees.</summary>
public sealed class Us3SharedStoreTests
{
    [Fact]
    public void US3_1_reports_from_two_worktrees_go_to_one_database_each_with_its_own_worktree_and_branch()
    {
        using var s = new ScenarioScript("W1", "W2");

        Located(s, "W1").Report(Reports.Make(agent: "Hodor"));
        Located(s, "W2").Report(Reports.Make(agent: "Floyd"));

        Assert.Equal(new[] { s.Repo.DatabasePath }, Directory.GetFiles(s.Repo.Root, "colony.db", SearchOption.AllDirectories));
        var rows = s.History()["rows"]!.AsArray();
        Assert.Equal(2, rows.Count);
        Assert.Equal((s.Repo.PathOf("W1"), "b1"), ((string)rows[0]!["worktree_path"]!, (string)rows[0]!["branch"]!));
        Assert.Equal((s.Repo.PathOf("W2"), "b2"), ((string)rows[1]!["worktree_path"]!, (string)rows[1]!["branch"]!));
    }

    [Fact]
    public void US3_2_a_query_from_W2_for_events_of_W1_returns_the_W1_events()
    {
        using var s = new ScenarioScript("W1", "W2");
        Located(s, "W1").Report(Reports.Make(agent: "Hodor", message: "one"));
        Located(s, "W2").Report(Reports.Make(agent: "Floyd"));
        Located(s, "W1").Report(Reports.Make(agent: "Hodor", message: "two"));

        var result = Located(s, "W2").History(new HistoryFilter { Worktree = s.Repo.PathOf("W1") });

        Assert.Equal(new[] { "one", "two" }, result.Rows.Select(r => (string)r["message"]!));
    }

    [Fact]
    public void US3_3_outside_any_repository_a_report_is_refused_and_nothing_is_created()
    {
        using var s = new ScenarioScript();

        var error = Assert.Throws<RepositoryNotFoundException>(() => RepositoryLocator.Locate(s.Repo.OutsidePath));

        Assert.Equal("no git repository found", error.Message);
        Assert.Empty(Directory.EnumerateFileSystemEntries(s.Repo.OutsidePath));
    }

    [Fact]
    public void The_locator_finds_the_worktree_top_and_branch_from_a_subfolder()
    {
        using var s = new ScenarioScript("W1");
        var sub = Directory.CreateDirectory(Path.Combine(s.Repo.PathOf("W1"), "src", "deep")).FullName;

        var repo = RepositoryLocator.Locate(sub);

        Assert.Equal(new RepositoryInfo(s.Repo.CommonDir, s.Repo.PathOf("W1"), "b1"), repo);
    }

    [Fact]
    public void The_locator_names_a_detached_head_and_the_main_worktree_shares_the_common_directory()
    {
        using var s = new ScenarioScript();
        s.Repo.AddDetachedWorktree("W3");

        Assert.Equal(new RepositoryInfo(s.Repo.CommonDir, s.Repo.PathOf("W3"), "(detached)"), RepositoryLocator.Locate(s.Repo.PathOf("W3")));
        Assert.Equal(new RepositoryInfo(s.Repo.CommonDir, s.Repo.MainPath, "main"), RepositoryLocator.Locate(s.Repo.MainPath));
    }

    [Fact]
    public void The_locator_gives_a_branch_with_a_slash_by_its_short_name()
    {
        using var s = new ScenarioScript();
        s.Repo.AddWorktree("W4", "feat/x");

        Assert.Equal("feat/x", RepositoryLocator.Locate(s.Repo.PathOf("W4")).Branch);
    }

    [Fact]
    public void The_locator_names_the_branch_of_a_repository_with_no_commit_yet()
    {
        using var s = new ScenarioScript();
        var fresh = Directory.CreateDirectory(Path.Combine(s.Repo.OutsidePath, "fresh")).FullName;
        FixtureRepo.Git(fresh, "init", "-q", "-b", "trunk");

        Assert.Equal(new RepositoryInfo(Path.Combine(fresh, ".git"), fresh, "trunk"), RepositoryLocator.Locate(fresh));
    }

    [Fact]
    public void A_worktree_filter_matches_the_path_however_it_is_written()
    {
        using var s = new ScenarioScript("W1");
        Located(s, "W1").Report(Reports.Make());

        var written = s.Repo.PathOf("W1").ToUpperInvariant().Replace('\\', '/') + "/";
        var result = s.Store("main").History(new HistoryFilter { Worktree = written });

        Assert.Single(result.Rows);
    }

    private static ColonyStore Located(ScenarioScript s, string worktree) =>
        new(RepositoryLocator.Locate(s.Repo.PathOf(worktree)), s.Clock);
}
