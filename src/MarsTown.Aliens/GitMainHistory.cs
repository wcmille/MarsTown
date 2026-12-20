using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using MarsTown.Colony.Sources;

namespace MarsTown.Aliens;

/// <summary>
/// The real <see cref="IMainHistory"/> (009 US6, research R18): a commit is on main when
/// <c>merge-base --is-ancestor &lt;commit&gt; main</c> (else <c>master</c>) exits 0 in <paramref name="folder"/>. Read-only,
/// through 003's <see cref="GitReader"/>. A value that is not 7 to 64 hex characters never reaches the command line;
/// commits found on main are remembered, since a commit on main stays there.
/// </summary>
public sealed partial class GitMainHistory(string folder) : IMainHistory
{
    private static readonly string[] MainNames = ["main", "master"];

    private readonly ConcurrentDictionary<string, byte> known = new(StringComparer.Ordinal);

    public string Folder { get; } = folder;

    public IReadOnlySet<string>? OnMain(IReadOnlyCollection<string> commits)
    {
        ArgumentNullException.ThrowIfNull(commits);
        var main = MainNames.FirstOrDefault(name => GitReader.Run(Folder, "rev-parse", "--verify", "--quiet", "refs/heads/" + name).ExitCode == 0);
        if (main is null)
        {
            return null;
        }

        foreach (var commit in commits.Where(c => Hex().IsMatch(c) && !known.ContainsKey(c)))
        {
            if (GitReader.Run(Folder, "merge-base", "--is-ancestor", commit, main).ExitCode == 0)
            {
                known.TryAdd(commit, 0);
            }
        }

        return commits.Where(known.ContainsKey).ToHashSet(StringComparer.Ordinal);
    }

    [GeneratedRegex("^[0-9a-fA-F]{7,64}$")]
    private static partial Regex Hex();
}
