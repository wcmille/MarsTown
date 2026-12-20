using MarsTown.Carol.Git;
using MarsTown.Colony;

namespace MarsTown.Carol;

/// <summary>
/// One trash item with its git facts (data-model.md <c>TrashItem</c>). <see cref="Path"/> is set for worktrees;
/// <see cref="Branch"/> is a worktree's branch (null when detached, and for kind <c>branch</c>); <see cref="Reason"/>
/// is 003's short reason (path-missing, merged, unmerged, detached).
/// </summary>
public sealed record TrashEntry(
    string Kind,
    string Name,
    string? Branch,
    string Head,
    string? Path,
    bool Prunable,
    bool Merged,
    IReadOnlyList<string> UnmergedCommits,
    IReadOnlyList<string> DirtyFiles,
    string? Locked,
    string Reason = "")
{
    public const string WorktreeKind = "worktree";
    public const string BranchKind = "branch";
}

/// <summary>
/// The trash items: which items exist comes from 003's <see cref="TrashRules"/> (research R2 is written there once);
/// this adds the facts Carol's guard needs: head, merged-ness of a detached head, unmerged commits, dirty files, lock.
/// </summary>
public static class TrashDeriver
{
    public static IReadOnlyList<TrashEntry> Derive(RepoFacts facts)
    {
        if (!facts.IsRepository)
        {
            return [];
        }

        var entries = new List<TrashEntry>();
        var seen = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var item in TrashRules.Derive(facts.State))
        {
            if (item.Kind == TrashEntry.WorktreeKind)
            {
                // Worktrees of one folder name come in git's order, as the rule lists them: the nth item is the nth worktree.
                var nth = seen.GetValueOrDefault(item.Name);
                seen[item.Name] = nth + 1;
                var worktree = facts.Linked.Where(w => !TrashRules.IsAntigravity(w.Path) && System.IO.Path.GetFileName(w.Path) == item.Name).ElementAt(nth);
                entries.Add(Worktree(facts, worktree, item.Reason));
            }
            else
            {
                var branch = facts.Branches.First(b => b.Name == item.Name);
                var merged = facts.Merged.Contains(branch.Name);
                entries.Add(new TrashEntry(TrashEntry.BranchKind, branch.Name, null, branch.Tip, null, false, merged, Commits(facts, branch.Name, merged), [], null, item.Reason));
            }
        }

        return entries;
    }

    private static TrashEntry Worktree(RepoFacts facts, LinkedWorktree w, string reason)
    {
        var head = w.Head ?? string.Empty;
        var merged = w.Branch is { } branch
            ? facts.Merged.Contains(branch)
            : facts.DefaultBranch is not null && head.Length > 0 && GitFacts.IsInDefault(facts.MainCheckout!, facts.DefaultBranch, head);
        var dirty = w.Prunable ? [] : GitFacts.DirtyFiles(w.Path);
        return new TrashEntry(TrashEntry.WorktreeKind, System.IO.Path.GetFileName(w.Path), w.Branch, head, w.Path, w.Prunable, merged, Commits(facts, head, merged), dirty, w.Locked, reason);
    }

    private static IReadOnlyList<string> Commits(RepoFacts facts, string head, bool merged) =>
        merged || facts.DefaultBranch is null || head.Length == 0 ? [] : GitFacts.UnmergedCommits(facts.MainCheckout!, facts.DefaultBranch, head);
}

/// <summary>The pile's size (data-model.md <c>Pile</c>): it grows with the count up to the cap.</summary>
public static class PileSizer
{
    public const int Cap = 12;

    public static int Size(int count) => Math.Min(Math.Max(count, 0), Cap);
}
