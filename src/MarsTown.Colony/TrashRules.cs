using MarsTown.Colony.Model;
using MarsTown.Colony.Sources;

namespace MarsTown.Colony;

/// <summary>
/// The trash rule (research R5, refined by feature 010 research R2): one item per worktree other than the main one
/// (git lists it first), its branch counted with it, and one per local branch other than the default that no worktree
/// has checked out. Worktrees under <c>.gemini/antigravity</c> are left out (Carol may not touch them). The trash is
/// the same from every worktree. The reason says why: the folder is gone, or the item is merged into the default
/// branch or not; a detached worktree is <c>detached</c> (merged-ness needs a git call, feature 010 makes it). Without
/// a default branch, branches are not judged and are left out. Order: worktrees, then branches, each by name.
/// </summary>
internal static class TrashRules
{
    public const string PathMissing = "path-missing";
    public const string Merged = "merged";
    public const string Unmerged = "unmerged";
    public const string Detached = "detached";

    public static IEnumerable<TrashItem> Derive(GitState git)
    {
        if (git.Worktrees.Count == 0)
        {
            yield break;
        }

        var linked = git.Worktrees.Skip(1).Where(w => !IsAntigravity(w.Path)).OrderBy(w => Path.GetFileName(w.Path), StringComparer.Ordinal);
        foreach (var worktree in linked)
        {
            var reason = worktree.Prunable ? PathMissing
                : worktree.Branch is null ? Detached
                : MergedOrNot(git, worktree.Branch);
            yield return new TrashItem("worktree", Path.GetFileName(worktree.Path), reason);
        }

        if (git.DefaultBranch is null)
        {
            yield break;
        }

        var checkedOut = git.Worktrees.Select(w => w.Branch).OfType<string>().ToHashSet(StringComparer.Ordinal);
        foreach (var branch in git.Branches.Where(b => b.Name != git.DefaultBranch && !checkedOut.Contains(b.Name)).OrderBy(b => b.Name, StringComparer.Ordinal))
        {
            yield return new TrashItem("branch", branch.Name, MergedOrNot(git, branch.Name));
        }
    }

    private static string MergedOrNot(GitState git, string branch) => git.Merged.Contains(branch) ? Merged : Unmerged;

    internal static bool IsAntigravity(string path) =>
        path.Replace('\\', '/').Contains("/.gemini/antigravity/", StringComparison.OrdinalIgnoreCase);
}
