using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace MarsTown.Colony.Sources;

/// <summary>Reads the opened folder's git state by running <c>git</c>; never writes. Five git calls per read.</summary>
public static class GitReader
{
    private static readonly string[] DefaultBranchNames = ["main", "master"];

    public static GitState Read(string folder)
    {
        var repo = Run(folder, "rev-parse", "--is-inside-work-tree", "--show-toplevel");
        var lines = Lines(repo.Output);
        if (repo.ExitCode != 0 || lines.Count < 2 || lines[0] != "true")
        {
            return GitState.NotARepository;
        }

        var current = Run(folder, "branch", "--show-current").Output;
        var worktrees = ParseWorktrees(Run(folder, "worktree", "list", "--porcelain").Output);
        var branches = Lines(Run(folder, "for-each-ref", "refs/heads", "--format=%(refname:short)%09%(objectname)").Output)
            .Select(l => l.Split('\t'))
            .Where(p => p.Length == 2)
            .Select(p => new BranchEntry(p[0], p[1]))
            .ToList();
        var defaultBranch = DefaultBranchNames.FirstOrDefault(name => branches.Any(b => b.Name == name));
        var merged = defaultBranch is null
            ? new HashSet<string>(StringComparer.Ordinal)
            : Lines(Run(folder, "branch", "--merged", defaultBranch, "--format=%(refname:short)").Output).ToHashSet(StringComparer.Ordinal);
        return new GitState(
            true,
            NormalizePath(lines[1]),
            current.Length == 0 ? null : current,
            worktrees,
            branches,
            defaultBranch,
            merged);
    }

    /// <summary>
    /// Who last changed the status line of <paramref name="relativePath"/> (<c>git blame</c>): the author name, or
    /// <c>uncommitted</c> when the line is not committed or git cannot say.
    /// </summary>
    public static string StatusLineAuthor(string folder, string relativePath)
    {
        const string Uncommitted = "uncommitted";
        var blame = Run(folder, "blame", "--porcelain", "-L", "/^\\*\\*Status\\*\\*:/,+1", "--", relativePath);
        var lines = Lines(blame.Output);
        if (blame.ExitCode != 0 || lines.Count == 0 || lines[0].StartsWith("0000000000", StringComparison.Ordinal))
        {
            return Uncommitted;
        }

        var author = lines.FirstOrDefault(l => l.StartsWith("author ", StringComparison.Ordinal));
        return author is null ? Uncommitted : author["author ".Length..];
    }

    /// <summary>A full path without a trailing separator, with the platform's separators; a drive or filesystem root keeps its own.</summary>
    public static string NormalizePath(string path)
    {
        var full = Path.GetFullPath(path);
        return full.Length > Path.GetPathRoot(full)?.Length ? full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) : full;
    }

    /// <summary>
    /// Parses <c>git worktree list --porcelain</c>: blocks of <c>worktree</c>, <c>HEAD</c>, <c>branch</c>, <c>locked</c>,
    /// <c>prunable</c>, <c>bare</c> lines. The main worktree comes first.
    /// </summary>
    internal static IReadOnlyList<WorktreeEntry> ParseWorktrees(string porcelain)
    {
        var entries = new List<WorktreeEntry>();
        string? path = null;
        string? branch = null;
        string? head = null;
        string? locked = null;
        var prunable = false;
        var bare = false;
        foreach (var line in porcelain.Split('\n').Select(l => l.TrimEnd('\r')).Append(string.Empty))
        {
            if (line.Length == 0)
            {
                if (path is not null && !bare)
                {
                    var full = NormalizePath(path);
                    entries.Add(new WorktreeEntry(full, branch, prunable || !Directory.Exists(full), head, locked));
                }

                (path, branch, head, locked, prunable, bare) = (null, null, null, null, false, false);
            }
            else if (line.StartsWith("worktree ", StringComparison.Ordinal))
            {
                path = line["worktree ".Length..];
            }
            else if (line.StartsWith("branch refs/heads/", StringComparison.Ordinal))
            {
                branch = line["branch refs/heads/".Length..];
            }
            else if (line.StartsWith("HEAD ", StringComparison.Ordinal))
            {
                head = line["HEAD ".Length..];
            }
            else if (line == "locked")
            {
                locked = "locked";
            }
            else if (line.StartsWith("locked ", StringComparison.Ordinal))
            {
                locked = line["locked ".Length..];
            }
            else if (line.StartsWith("prunable", StringComparison.Ordinal))
            {
                prunable = true;
            }
            else if (line == "bare")
            {
                bare = true;
            }
        }

        return entries;
    }

    /// <summary>Runs git in <paramref name="folder"/>; a git that cannot start counts as a failed call.</summary>
    internal static (int ExitCode, string Output) Run(string folder, params string[] args)
    {
        var psi = new ProcessStartInfo("git")
        {
            WorkingDirectory = folder,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            StandardOutputEncoding = Encoding.UTF8,
        };
        foreach (var arg in args)
        {
            psi.ArgumentList.Add(arg);
        }

        try
        {
            using var process = Process.Start(psi);
            if (process is null)
            {
                return (-1, string.Empty);
            }

            var stderr = process.StandardError.ReadToEndAsync();
            var stdout = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            _ = stderr.Result;
            return (process.ExitCode, stdout.Trim());
        }
        catch (Win32Exception)
        {
            return (-1, string.Empty);
        }
    }

    private static List<string> Lines(string output) =>
        [.. output.Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.Length > 0)];
}
