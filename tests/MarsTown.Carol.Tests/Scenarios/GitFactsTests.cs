using MarsTown.Carol.Git;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Carol.Tests.Scenarios;

/// <summary>T004: what Carol reads from git (research R3), on a real fixture repository.</summary>
public sealed class GitFactsTests : IDisposable
{
    private readonly FixtureRepo repo = new();

    public void Dispose() => repo.Dispose();

    [Fact]
    public void Reads_the_linked_worktrees_with_branch_head_and_lock_and_the_main_checkout_apart()
    {
        var work = repo.AddWorktree("wt1", "feature-a");
        Commit(work, "add work");
        FixtureRepo.Git(repo.MainPath, "branch", "extra");
        FixtureRepo.Git(repo.MainPath, "worktree", "lock", "--reason", "busy here", work);

        var facts = GitFacts.Read(repo.MainPath);

        var linked = Assert.Single(facts.Linked);
        Assert.Equal("feature-a", linked.Branch);
        Assert.Equal(FixtureRepo.Git(work, "rev-parse", "HEAD"), linked.Head);
        Assert.Equal("busy here", linked.Locked);
        Assert.False(linked.Prunable);
        Assert.Equal(Full(work), linked.Path, ignoreCase: true);
        Assert.Equal(Full(repo.MainPath), facts.MainCheckout, ignoreCase: true);
        Assert.Equal("main", facts.DefaultBranch);
        Assert.Equal(["extra", "feature-a", "main"], facts.Branches.Select(b => b.Name).Order(StringComparer.Ordinal));
        Assert.Contains("extra", facts.Merged);
        Assert.DoesNotContain("feature-a", facts.Merged);
    }

    [Fact]
    public void Reads_the_same_from_a_linked_worktree_as_from_the_main_checkout()
    {
        var work = repo.AddWorktree("wt1", "feature-a");

        var fromMain = GitFacts.Read(repo.MainPath);
        var fromWork = GitFacts.Read(work);

        Assert.Equal(Full(repo.MainPath), fromWork.MainCheckout, ignoreCase: true);
        Assert.Equal(fromMain.MainCheckout, fromWork.MainCheckout, ignoreCase: true);
        Assert.Equal(Full(work), Assert.Single(fromWork.Linked).Path, ignoreCase: true);
        Assert.Equal(fromMain.Linked.Select(w => w.Path), fromWork.Linked.Select(w => w.Path));
    }

    [Fact]
    public void Names_the_commits_not_in_main_and_the_uncommitted_files()
    {
        var work = repo.AddWorktree("wt1", "feature-a");
        Commit(work, "add work");
        File.WriteAllText(Path.Combine(work, "notes.txt"), "draft");

        var commits = GitFacts.UnmergedCommits(repo.MainPath, "main", "feature-a");
        var dirty = GitFacts.DirtyFiles(work);

        var commit = Assert.Single(commits);
        Assert.Equal(FixtureRepo.Git(work, "rev-parse", "--short", "HEAD") + " add work", commit);
        Assert.Equal(["notes.txt"], dirty);
        Assert.Empty(GitFacts.DirtyFiles(repo.MainPath));
    }

    [Fact]
    public void A_detached_head_is_merged_only_when_main_contains_it()
    {
        var detached = repo.AddDetachedWorktree("wt-detached");
        var head = FixtureRepo.Git(detached, "rev-parse", "HEAD");

        Assert.True(GitFacts.IsInDefault(repo.MainPath, "main", head));

        Commit(detached, "lost work");
        Assert.False(GitFacts.IsInDefault(repo.MainPath, "main", FixtureRepo.Git(detached, "rev-parse", "HEAD")));
    }

    [Fact]
    public void A_folder_outside_any_repository_is_not_a_repository()
    {
        var facts = GitFacts.Read(repo.OutsidePath);

        Assert.False(facts.IsRepository);
        Assert.Empty(facts.Linked);
    }

    private static string Full(string path) => Path.GetFullPath(path).TrimEnd('\\', '/');

    internal static void Commit(string worktree, string subject) =>
        FixtureRepo.Git(worktree, "-c", "user.name=fixture", "-c", "user.email=fixture@example.invalid", "commit", "-q", "--allow-empty", "-m", subject);
}
