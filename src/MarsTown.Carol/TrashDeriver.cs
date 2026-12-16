using MarsTown.Carol.Git;

namespace MarsTown.Carol;

/// <summary>
/// One trash item with its git facts (data-model.md <c>TrashItem</c>). <see cref="Path"/> is set for worktrees;
/// <see cref="Branch"/> is a worktree's branch (null when detached, and for kind <c>branch</c>).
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
    string? Locked)
{
    public const string WorktreeKind = "worktree";
    public const string BranchKind = "branch";
}

/// <summary>
/// The trash items (research R2): one per linked worktree, its branch named in the item, and one per local branch
/// other than the default that no worktree has checked out. Worktrees under <c>.gemini/antigravity</c> are left out,
/// as Carol's definition forbids touching them. This refines 003's <c>TrashRules</c> (003 research R5).
/// </summary>
public static class TrashDeriver
{
    public static IReadOnlyList<TrashEntry> Derive(RepoFacts facts)
    {
        if (!facts.IsRepository)
        {
            return [];
        }

        var checkedOut = facts.Linked.Select(w => w.Branch).Append(facts.MainBranch).OfType<string>().ToHashSet(StringComparer.Ordinal);
        var worktrees = facts.Linked
            .Where(w => !IsAntigravity(w.Path))
            .Select(w => Worktree(facts, w))
            .OrderBy(e => e.Name, StringComparer.Ordinal);
        var branches = facts.Branches
            .Where(b => b.Name != facts.DefaultBranch && !checkedOut.Contains(b.Name))
            .Select(b => new TrashEntry(TrashEntry.BranchKind, b.Name, null, b.Tip, null, false, facts.Merged.Contains(b.Name), Commits(facts, b.Name, facts.Merged.Contains(b.Name)), [], null))
            .OrderBy(e => e.Name, StringComparer.Ordinal);
        return [.. worktrees, .. branches];
    }

    private static TrashEntry Worktree(RepoFacts facts, LinkedWorktree w)
    {
        var head = w.Head ?? string.Empty;
        var merged = w.Branch is { } branch
            ? facts.Merged.Contains(branch)
            : facts.DefaultBranch is not null && head.Length > 0 && GitFacts.IsInDefault(facts.MainCheckout!, facts.DefaultBranch, head);
        var dirty = w.Prunable ? [] : GitFacts.DirtyFiles(w.Path);
        return new TrashEntry(TrashEntry.WorktreeKind, System.IO.Path.GetFileName(w.Path), w.Branch, head, w.Path, w.Prunable, merged, Commits(facts, head, merged), dirty, w.Locked);
    }

    private static IReadOnlyList<string> Commits(RepoFacts facts, string head, bool merged) =>
        merged || facts.DefaultBranch is null || head.Length == 0 ? [] : GitFacts.UnmergedCommits(facts.MainCheckout!, facts.DefaultBranch, head);

    private static bool IsAntigravity(string path) =>
        path.Replace('\\', '/').Contains("/.gemini/antigravity/", StringComparison.OrdinalIgnoreCase);
}

/// <summary>The pile's size (data-model.md <c>Pile</c>): it grows with the count up to the cap.</summary>
public static class PileSizer
{
    public const int Cap = 12;

    public static int Size(int count) => Math.Min(Math.Max(count, 0), Cap);
}
