using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using MarsTown.Colony.Sources;

namespace MarsTown.Aliens;

/// <summary>
/// The real <see cref="IMainHistory"/> (009 US6, research R18): a commit is on main when
/// <c>merge-base --is-ancestor &lt;commit&gt; &lt;tip&gt;</c> exits 0 in <paramref name="folder"/>, the tip being that of
/// <c>main</c> (else <c>master</c>). Read-only, through 003's <see cref="GitReader"/> unless <paramref name="run"/> is
/// given. A value that is not 7 to 64 hex characters never reaches the command line. Commits found on main are
/// remembered, since a commit on main stays there; a commit not on main is asked about again only when the tip moves,
/// so a refresh with no new commit and no new tip starts one process.
/// </summary>
public sealed partial class GitMainHistory(string folder, GitRun? run = null) : IMainHistory
{
    private static readonly string[] MainRefs = ["refs/heads/main", "refs/heads/master"];

    private readonly GitRun run = run ?? GitReader.Run;

    private readonly ConcurrentDictionary<string, byte> known = new(StringComparer.Ordinal);

    /// <summary>Commits not on main, each with the tip it was not on.</summary>
    private readonly ConcurrentDictionary<string, string> notOnMainAt = new(StringComparer.Ordinal);

    public string Folder { get; } = folder;

    public IReadOnlySet<string>? OnMain(IReadOnlyCollection<string> commits)
    {
        ArgumentNullException.ThrowIfNull(commits);
        var tip = MainTip();
        if (tip is null)
        {
            return null;
        }

        foreach (var commit in commits.Where(c => Hex().IsMatch(c) && !known.ContainsKey(c) && !NotOnMainAt(c, tip)))
        {
            if (run(Folder, "merge-base", "--is-ancestor", commit, tip).ExitCode == 0)
            {
                known.TryAdd(commit, 0);
                notOnMainAt.TryRemove(commit, out _);
            }
            else
            {
                notOnMainAt[commit] = tip;
            }
        }

        return commits.Where(known.ContainsKey).ToHashSet(StringComparer.Ordinal);
    }

    private bool NotOnMainAt(string commit, string tip) =>
        notOnMainAt.TryGetValue(commit, out var at) && string.Equals(at, tip, StringComparison.Ordinal);

    /// <summary>The commit main points at, else master's; null when there is neither or the repository cannot say. One process.</summary>
    private string? MainTip()
    {
        var refs = run(Folder, "for-each-ref", "--format=%(refname)%09%(objectname)", MainRefs[0], MainRefs[1]);
        if (refs.ExitCode != 0)
        {
            return null;
        }

        var tips = GitReader.Lines(refs.Output)
            .Select(l => l.Split('\t'))
            .Where(p => p.Length == 2 && Hex().IsMatch(p[1]))
            .ToDictionary(p => p[0], p => p[1], StringComparer.Ordinal);
        return MainRefs.Select(tips.GetValueOrDefault).FirstOrDefault(t => t is not null);
    }

    [GeneratedRegex("^[0-9a-fA-F]{7,64}$")]
    private static partial Regex Hex();
}
