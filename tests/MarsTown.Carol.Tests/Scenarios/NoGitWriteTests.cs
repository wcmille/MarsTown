using MarsTown.Carol.Git;
using MarsTown.Carol.Tests.Doubles;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Carol.Tests.Scenarios;

/// <summary>T007: the game's git calls are read-only (FR-008), checked by a shim git that refuses writes.</summary>
[Collection(GitShimCollection.Name)]
public sealed class NoGitWriteTests : IDisposable
{
    private readonly FixtureRepo repo = new();

    public void Dispose() => repo.Dispose();

    [Fact]
    public void Carol_reads_git_through_the_shim_and_the_shim_refuses_a_worktree_remove()
    {
        var work = repo.AddWorktree("wt1", "feature-a");
        GitFactsTests.Commit(work, "add work");

        using var shim = GitShim.Install();
        var facts = GitFacts.Read(repo.MainPath);
        GitFacts.DirtyFiles(work);
        GitFacts.UnmergedCommits(repo.MainPath, "main", "feature-a");
        GitFacts.IsInDefault(repo.MainPath, "main", "feature-a");

        Assert.Equal("feature-a", Assert.Single(facts.Linked).Branch);
        Assert.Contains(shim.Calls, c => c.StartsWith("ok worktree list", StringComparison.Ordinal));
        Assert.Contains(shim.Calls, c => c.StartsWith("ok status", StringComparison.Ordinal));
        Assert.Empty(shim.Refused);

        var exit = GitShim.Run(repo.MainPath, "worktree", "remove", "--force", work);

        Assert.NotEqual(0, exit);
        Assert.True(Directory.Exists(work));
        Assert.Equal(["worktree remove --force " + work], shim.Refused);
    }

    [Fact]
    public void The_whole_flow_list_approve_sweep_and_view_uses_only_read_only_git_from_the_game()
    {
        repo.AddWorktree("stale", "stale-b");
        FixtureRepo.Git(repo.MainPath, "branch", "old-x");
        var clock = new TestClock();
        var carol = new CarolDouble(repo, clock);

        using var shim = GitShim.Install();
        var listId = carol.MakeList();
        var approval = ApprovalService.Approve(repo.MainPath, carol.Store, "commander", listId, confirmedRestOverride: false);
        var waiting = TrashSection.Build(repo.MainPath, carol.Store, clock);
        carol.StartSweep(listId);
        carol.Sweep(listId);
        var after = TrashSection.Build(repo.MainPath, carol.Store, clock);

        Assert.Equal(ApprovalOutcome.Recorded, approval.Outcome);
        Assert.Equal("approved_ready", waiting.Beacon!.State);
        Assert.Equal(0, after.Count);
        Assert.NotEmpty(shim.Calls);
        Assert.Equal([], shim.Refused);
    }

    [Theory]
    [InlineData("worktree", "remove", "--force")]
    [InlineData("branch", "-D", "feature-a")]
    [InlineData("commit", "-m", "x")]
    [InlineData("merge", "feature-a")]
    [InlineData("push")]
    public void The_library_refuses_a_git_write_before_any_process_starts(params string[] args)
    {
        var work = repo.AddWorktree("wt1", "feature-a");
        string[] call = args[0] == "worktree" ? [.. args, work] : args;

        using var shim = GitShim.Install();
        var error = Assert.Throws<InvalidOperationException>(() => ReadOnlyGit.Run(repo.MainPath, call));

        Assert.StartsWith("not a read-only git call", error.Message, StringComparison.Ordinal);
        Assert.Empty(shim.Calls);
        Assert.True(Directory.Exists(work));
    }
}
