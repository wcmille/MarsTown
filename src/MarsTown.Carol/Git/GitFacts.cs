using System.Security.Cryptography;
using System.Text;
using MarsTown.Colony.Sources;

namespace MarsTown.Carol.Git;

/// <summary>A worktree other than the main checkout: its path, branch (null when detached), head, lock reason and whether its folder is gone.</summary>
public sealed record LinkedWorktree(string Path, string? Branch, string? Head, string? Locked, bool Prunable);

/// <summary>
/// What Carol reads from git (research R3). <see cref="MainCheckout"/> is the repository's main worktree, the same
/// from every worktree, on <see cref="MainBranch"/>; <see cref="Merged"/> holds the local branches merged into <see cref="DefaultBranch"/>.
/// </summary>
public sealed record RepoFacts(
    bool IsRepository,
    string? MainCheckout,
    string? DefaultBranch,
    IReadOnlyList<LinkedWorktree> Linked,
    IReadOnlyList<BranchEntry> Branches,
    IReadOnlySet<string> Merged,
    string? MainBranch = null)
{
    public static RepoFacts NotARepository { get; } = new(false, null, null, [], [], new HashSet<string>(StringComparer.Ordinal));

    /// <summary>003's reading the facts came from, for 003's trash rule.</summary>
    public GitState State { get; init; } = GitState.NotARepository;
}

/// <summary>Reads git for Carol's trash, on top of 003's <see cref="GitReader"/>; never writes.</summary>
public static class GitFacts
{
    /// <summary>The worktrees and branches of the repository that holds <paramref name="folder"/>.</summary>
    public static RepoFacts Read(string folder)
    {
        var state = GitReader.Read(folder);
        if (!state.IsRepository || state.Worktrees.Count == 0)
        {
            return RepoFacts.NotARepository;
        }

        // git lists the main worktree first, from every worktree of the repository.
        var linked = state.Worktrees.Skip(1)
            .Select(w => new LinkedWorktree(w.Path, w.Branch, w.Head, w.Locked, w.Prunable))
            .ToList();
        return new RepoFacts(true, state.Worktrees[0].Path, state.DefaultBranch, linked, state.Branches, state.Merged, state.Worktrees[0].Branch) { State = state };
    }

    /// <summary>Commits reachable from <paramref name="head"/> and not from the default branch, as "short-sha subject".</summary>
    public static IReadOnlyList<string> UnmergedCommits(string folder, string defaultBranch, string head) =>
        ReadOnlyGit.Lines(ReadOnlyGit.Run(folder, "log", $"{defaultBranch}..{head}", "--format=%h %s").Output);

    /// <summary>
    /// The paths <c>git status --porcelain</c> lists in <paramref name="worktree"/>, or a diagnostic entry if git fails.
    /// Read with <c>-z</c>, so a path with spaces or other characters git would quote comes back as itself; a rename
    /// or copy is named by its new path.
    /// </summary>
    public static IReadOnlyList<string> DirtyFiles(string worktree)
    {
        var result = ReadOnlyGit.Run(worktree, "status", "--porcelain", "-z");
        if (result.ExitCode != 0)
        {
            return [$"git status failed (exit {result.ExitCode})"];
        }

        var paths = new List<string>();
        var entries = result.Output.Split('\0', StringSplitOptions.RemoveEmptyEntries);
        for (var i = 0; i < entries.Length; i++)
        {
            var entry = entries[i];
            if (entry.Length < 4)
            {
                continue;
            }

            paths.Add(entry[3..]);
            if (entry[0] is 'R' or 'C' || entry[1] is 'R' or 'C')
            {
                // With -z a rename or copy is followed by its original path as an entry of its own.
                i++;
            }
        }

        return paths;
    }

    /// <summary>True when the default branch contains <paramref name="head"/>.</summary>
    public static bool IsInDefault(string folder, string defaultBranch, string head) =>
        ReadOnlyGit.Run(folder, "merge-base", "--is-ancestor", head, defaultBranch).ExitCode == 0;

    /// <summary>The fingerprint of research R4: SHA-256 hex of the sorted <c>kind|name|head</c> lines of the trash.</summary>
    public static string Fingerprint(IEnumerable<TrashEntry> items)
    {
        var lines = items.Select(i => $"{i.Kind}|{i.Name}|{i.Head}").Order(StringComparer.Ordinal);
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', lines))));
    }
}
