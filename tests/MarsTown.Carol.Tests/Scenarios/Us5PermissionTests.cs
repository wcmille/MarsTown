using MarsTown.Carol.Tests.Doubles;
using MarsTown.Colony.Permissions;
using MarsTown.Desk;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Carol.Tests.Scenarios;

/// <summary>T026, T029, US5: only the developer approves Carol's list; the game changes nothing in the repo (FR-007, FR-008, SC-004).</summary>
public sealed class Us5PermissionTests : IDisposable
{
    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();
    private readonly CarolDouble carol;

    public Us5PermissionTests()
    {
        carol = new CarolDouble(repo, clock);
        repo.AddWorktree("stale", "stale-b");
        FixtureRepo.Git(repo.MainPath, "branch", "old-x");
    }

    public void Dispose() => repo.Dispose();

    [Theory]
    [InlineData("agent")]
    [InlineData("watney")]
    [InlineData("bob")]
    [InlineData("Commander")]
    public void Sc1_anyone_but_the_commander_is_refused_as_watney_declining_and_nothing_is_recorded(string actor)
    {
        var listId = carol.MakeList();
        var before = View().ToJson().ToJsonString();

        var result = ApprovalService.Approve(repo.MainPath, carol.Store, actor, listId, confirmedRestOverride: true);

        Assert.Equal(ApprovalOutcome.Refused, result.Outcome);
        Assert.Equal($"Watney declines: {actor} may not approve Carol's list", result.Message);
        Assert.Empty(carol.Store.History(new HistoryFilter { Agent = "Commander" }).Rows);
        Assert.Equal(before, View().ToJson().ToJsonString());
    }

    [Fact]
    public void Sc2_after_the_commanders_approval_the_repo_is_unchanged_until_carol_reports()
    {
        var listId = carol.MakeList();
        var before = RepoState();

        Assert.Equal(ApprovalOutcome.Recorded, ApprovalService.Approve(repo.MainPath, carol.Store, "commander", listId, false).Outcome);

        Assert.Equal(before, RepoState());
        Assert.Equal(2, View().Count);
    }

    [Fact]
    public void The_permission_table_lists_approve_carol_list_once_for_the_commander_only_beside_006s_rows()
    {
        var table = CarolPermissions.Register(DeskPermissions.Register(PermissionTable.Default));

        var row = Assert.Single(table.Actions, a => a.Name == CarolPermissions.ApproveCarolList);
        Assert.Equal([Actor.Commander], row.Allowed);
        Assert.Equal("feature 10", row.OwnedBy);
        Assert.Throws<ArgumentException>(() => CarolPermissions.Register(table));
    }

    /// <summary>Branch tips, the worktree list and each worktree's status: what any write would change.</summary>
    private string RepoState() => string.Join(
        "\n",
        FixtureRepo.Git(repo.MainPath, "for-each-ref", "refs/heads", "--format=%(refname) %(objectname)"),
        FixtureRepo.Git(repo.MainPath, "worktree", "list", "--porcelain"),
        FixtureRepo.Git(repo.PathOf("stale"), "status", "--porcelain"),
        FixtureRepo.Git(repo.MainPath, "status", "--porcelain"));

    private TrashView View() => TrashSection.Build(repo.MainPath, carol.Store, clock);
}
