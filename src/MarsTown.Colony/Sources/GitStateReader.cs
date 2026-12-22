using System.Collections.Concurrent;

namespace MarsTown.Colony.Sources;

/// <summary>
/// Reads a folder's git state through <paramref name="run"/>: five git calls per read. Never writes. A read is kept
/// with the <see cref="GitFingerprint"/> taken before it, and the next read of the folder with the same fingerprint
/// starts no git: none of the five outputs depends on the working tree, only on the HEADs, refs, configs and
/// worktree records the fingerprint covers. Whether a worktree's folder is gone is checked again on every read.
/// </summary>
public sealed class GitStateReader(GitRun run)
{
    private static readonly string[] DefaultBranchNames = ["main", "master"];

    private readonly ConcurrentDictionary<string, Kept> kept = new(StringComparer.OrdinalIgnoreCase);

    public GitState Read(string folder)
    {
        var stamp = GitFingerprint.Of(folder);
        if (stamp is not null && kept.TryGetValue(folder, out var hit) && string.Equals(hit.Stamp, stamp, StringComparison.Ordinal))
        {
            return hit.State with { Worktrees = GitReader.ParseWorktrees(hit.Porcelain) };
        }

        var (state, porcelain, complete) = ReadFresh(folder);
        if (stamp is not null && complete)
        {
            kept[folder] = new Kept(stamp, state, porcelain);
        }

        return state;
    }

    /// <summary>The state from git, the worktree list as git wrote it, and whether every call succeeded.</summary>
    private (GitState State, string Porcelain, bool Complete) ReadFresh(string folder)
    {
        var repo = run(folder, "rev-parse", "--is-inside-work-tree", "--show-toplevel");
        var lines = GitReader.Lines(repo.Output);
        if (repo.ExitCode != 0 || lines.Count < 2 || lines[0] != "true")
        {
            return (GitState.NotARepository, string.Empty, false);
        }

        var current = run(folder, "branch", "--show-current");
        var porcelain = run(folder, "worktree", "list", "--porcelain");
        var refs = run(folder, "for-each-ref", "refs/heads", "--format=%(refname:short)%09%(objectname)");
        var branches = GitReader.Lines(refs.Output)
            .Select(l => l.Split('\t'))
            .Where(p => p.Length == 2)
            .Select(p => new BranchEntry(p[0], p[1]))
            .ToList();
        var defaultBranch = DefaultBranchNames.FirstOrDefault(name => branches.Any(b => b.Name == name));
        var merged = defaultBranch is null
            ? (ExitCode: 0, Output: string.Empty)
            : run(folder, "branch", "--merged", defaultBranch, "--format=%(refname:short)");
        var state = new GitState(
            true,
            GitReader.NormalizePath(lines[1]),
            current.Output.Length == 0 ? null : current.Output,
            GitReader.ParseWorktrees(porcelain.Output),
            branches,
            defaultBranch,
            GitReader.Lines(merged.Output).ToHashSet(StringComparer.Ordinal));
        var complete = current.ExitCode == 0 && porcelain.ExitCode == 0 && refs.ExitCode == 0 && merged.ExitCode == 0;
        return (state, porcelain.Output, complete);
    }

    private sealed record Kept(string Stamp, GitState State, string Porcelain);
}
