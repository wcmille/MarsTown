using MarsTown.Carol.Git;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Carol.Tests.Floyd;

public sealed class DirtyFilesTests : IDisposable
{
    private readonly FixtureRepo repo = new();

    public void Dispose() => repo.Dispose();

    [Fact]
    public void Broken_worktree_git_status_is_not_reported_clean_and_is_classified_ask()
    {
        var work = Path.Combine(repo.OutsidePath, "wt-broken");
        Directory.CreateDirectory(work);
        File.WriteAllText(Path.Combine(work, ".git"), "gitdir: nonexistent");

        var dirty = GitFacts.DirtyFiles(work);
        var entry = new TrashEntry(TrashEntry.WorktreeKind, "wt-broken", "feature-broken", "abc123", work, false, true, [], dirty, null, "merged");
        var safety = ItemSafety.Of(entry, null);

        Assert.NotEmpty(dirty);
        Assert.False(safety.SafeToRemove);
        Assert.Equal(ItemSafety.Ask, safety.Class);
    }
}
