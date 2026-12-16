using MarsTown.Colony.Model;
using MarsTown.Colony.Sources;

namespace MarsTown.Colony;

/// <summary>
/// The trash rule (research R5). A worktree other than the opened one is trash when its folder is gone, or when its
/// branch (not the default) is merged into the default branch and no live agent report is in it. A local branch other
/// than the default and the opened one's is trash when it is merged into the default branch, its tip differs from the
/// default's, and it is not the branch of a live worktree. Without a default branch only gone worktrees are trash.
/// </summary>
internal static class TrashRules
{
    public const string PathMissing = "path-missing";
    public const string Merged = "merged";

    public static IEnumerable<TrashItem> Derive(GitState git, IReadOnlyCollection<string> liveWorktrees)
    {
        var live = liveWorktrees.Select(GitReader.NormalizePath).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var others = git.Worktrees.Where(w => !string.Equals(w.Path, git.TopLevel, StringComparison.OrdinalIgnoreCase)).ToList();
        foreach (var worktree in others)
        {
            if (worktree.Prunable)
            {
                yield return new TrashItem("worktree", Path.GetFileName(worktree.Path), PathMissing);
            }
            else if (IsMergedAway(git, worktree.Branch) && !live.Contains(worktree.Path))
            {
                yield return new TrashItem("worktree", Path.GetFileName(worktree.Path), Merged);
            }
        }

        if (git.DefaultBranch is null)
        {
            yield break;
        }

        var defaultTip = git.Branches.First(b => b.Name == git.DefaultBranch).Tip;
        var liveBranches = git.Worktrees.Where(w => live.Contains(w.Path)).Select(w => w.Branch).OfType<string>().ToHashSet(StringComparer.Ordinal);
        foreach (var branch in git.Branches)
        {
            if (IsMergedAway(git, branch.Name) && branch.Name != git.CurrentBranch && branch.Tip != defaultTip && !liveBranches.Contains(branch.Name))
            {
                yield return new TrashItem("branch", branch.Name, Merged);
            }
        }
    }

    /// <summary>A branch other than the default that the default branch has merged.</summary>
    private static bool IsMergedAway(GitState git, string? branch) =>
        branch is not null && git.DefaultBranch is not null && branch != git.DefaultBranch && git.Merged.Contains(branch);
}
