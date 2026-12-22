namespace MarsTown.Colony.Sources;

/// <summary>
/// Reads the opened folder's git state by running <c>git</c>; never writes. Five git calls per read, none while the
/// repository's refs stand still (<see cref="GitStateReader"/>). Git runs through an <see cref="Store.IGitProcess"/>:
/// Store's <see cref="Store.GitProcess.Shared"/> by default, any other given to <see cref="Runner"/> or
/// <see cref="StatusLineAuthor(string, string, Store.IGitProcess)"/>.
/// </summary>
public static class GitReader
{
    private static readonly GitRun Default = Runner(Store.GitProcess.Shared);

    private static readonly GitStateReader Shared = new(Default);

    /// <summary>The git state of <paramref name="folder"/>, through one reader shared by the whole app.</summary>
    public static GitState Read(string folder) => Shared.Read(folder);

    /// <summary>
    /// Who last changed the status line of <paramref name="relativePath"/> (<c>git blame</c>): the author name, or
    /// <c>uncommitted</c> when the line is not committed or git cannot say.
    /// </summary>
    public static string StatusLineAuthor(string folder, string relativePath) =>
        StatusLineAuthor(folder, relativePath, Store.GitProcess.Shared);

    /// <inheritdoc cref="StatusLineAuthor(string, string)"/>
    public static string StatusLineAuthor(string folder, string relativePath, Store.IGitProcess git)
    {
        const string Uncommitted = "uncommitted";
        var run = Runner(git);
        var blame = run(folder, "blame", "--porcelain", "-L", "/^\\*\\*Status\\*\\*:/,+1", "--", relativePath);
        var lines = Lines(blame.Output);
        if (blame.ExitCode != 0 || lines.Count == 0 || lines[0].StartsWith("0000000000", StringComparison.Ordinal))
        {
            return Uncommitted;
        }

        var author = lines.FirstOrDefault(l => l.StartsWith("author ", StringComparison.Ordinal));
        return author is null ? Uncommitted : author["author ".Length..];
    }

    /// <summary>A full path without a trailing separator, with the platform's separators; a drive or filesystem root keeps its own.</summary>
    public static string NormalizePath(string path) => Store.RepositoryLocator.FullPath(path);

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

    /// <summary>
    /// A <see cref="GitRun"/> that runs git through <paramref name="git"/>, output trimmed; a git that cannot start counts
    /// as a failed call: exit code -1 and no output.
    /// </summary>
    public static GitRun Runner(Store.IGitProcess git)
    {
        ArgumentNullException.ThrowIfNull(git);
        return (folder, args) => git.Run(folder, args) is { Started: true } result ? (result.ExitCode, result.Output.Trim()) : (-1, string.Empty);
    }

    /// <summary>Runs git in <paramref name="folder"/> through Store's shared git process (<see cref="Runner"/>).</summary>
    internal static (int ExitCode, string Output) Run(string folder, params string[] args) => Default(folder, args);

    /// <summary>The non-empty lines of git's output, each without a trailing carriage return. Carol's read-only git uses it too.</summary>
    internal static List<string> Lines(string output) =>
        [.. output.Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.Length > 0)];
}
