using MarsTown.Store.Tests.Harness;

namespace MarsTown.Aliens.Tests.Slow;

/// <summary>009 T066 (US6): the real main-history port on a temp repository. Slow: it runs git.</summary>
[Trait("Category", "Slow")]
public sealed class GitMainHistoryTests : IDisposable
{
    private readonly FixtureRepo repo = new();

    public void Dispose() => repo.Dispose();

    private string Commit(string worktree, string message)
    {
        FixtureRepo.Git(worktree, "-c", "user.name=fixture", "-c", "user.email=fixture@example.invalid", "commit", "-q", "--allow-empty", "-m", message);
        return FixtureRepo.Git(worktree, "rev-parse", "HEAD");
    }

    [Fact]
    public void A_commit_on_main_is_found_and_one_only_on_a_side_branch_or_unknown_is_not()
    {
        var side = repo.AddWorktree("side", "fix-a");
        var onMain = Commit(repo.MainPath, "fix on main");
        var onSide = Commit(side, "fix on a side branch");

        var found = new GitMainHistory(repo.MainPath).OnMain([onMain, onSide, "0123456789abcdef0123456789abcdef01234567", "not-hex!"]);

        Assert.Equal([onMain], found!);
    }

    [Fact]
    public void A_side_commit_merged_into_main_is_found_from_the_side_worktree()
    {
        var side = repo.AddWorktree("side", "fix-a");
        var fix = Commit(side, "the fix");
        FixtureRepo.Git(repo.MainPath, "-c", "user.name=fixture", "-c", "user.email=fixture@example.invalid", "merge", "-q", "--no-ff", "-m", "merge", "fix-a");

        Assert.Equal([fix[..7]], new GitMainHistory(side).OnMain([fix[..7]])!);
    }

    [Fact]
    public void Without_main_or_master_the_answer_is_null()
    {
        FixtureRepo.Git(repo.MainPath, "branch", "-m", "main", "trunk");

        Assert.Null(new GitMainHistory(repo.MainPath).OnMain(["abc1234"]));
    }
}
