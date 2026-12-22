using System.ComponentModel;

namespace MarsTown.Store;

/// <summary>
/// Finds the repository and worktree of a directory through git (research R2). It only reads:
/// <c>git rev-parse</c> and <c>git symbolic-ref</c>.
/// </summary>
public static class RepositoryLocator
{
    public static RepositoryInfo Locate(string directory) => Locate(directory, GitProcess.Shared);

    /// <summary>As <see cref="Locate(string)"/>, through <paramref name="git"/>.</summary>
    internal static RepositoryInfo Locate(string directory, IGitProcess git)
    {
        if (!Directory.Exists(directory))
        {
            throw new RepositoryNotFoundException();
        }

        // One git process: HEAD's full name is refs/heads/<branch>, or HEAD when it is detached. Outside a
        // repository it prints nothing; in one with no commit yet it prints the two paths and fails on HEAD.
        var (ok, output) = RunGitOutput(git, directory, "rev-parse", "--path-format=absolute", "--git-common-dir", "--show-toplevel", "--symbolic-full-name", "HEAD");
        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length < 2)
        {
            throw new RepositoryNotFoundException();
        }

        string? branch;
        if (ok)
        {
            const string BranchPrefix = "refs/heads/";
            var head = lines is [_, _, var name] ? name.Trim() : string.Empty;
            branch = head.StartsWith(BranchPrefix, StringComparison.Ordinal) ? head[BranchPrefix.Length..] : null;
        }
        else
        {
            branch = RunGit(git, directory, "symbolic-ref", "--short", "-q", "HEAD")?.Trim();
        }

        return new RepositoryInfo(
            NormalizePath(lines[0]),
            NormalizePath(lines[1]),
            string.IsNullOrEmpty(branch) ? RepositoryInfo.DetachedBranch : branch);
    }

    /// <summary>As <see cref="Locate(string)"/>, but null when the directory is not in a git repository (or does not exist).</summary>
    public static RepositoryInfo? TryLocate(string directory)
    {
        try
        {
            return Locate(directory);
        }
        catch (RepositoryNotFoundException)
        {
            return null;
        }
    }

    /// <summary>An absolute path with the platform's separators and no trailing separator; surrounding whitespace is trimmed first.</summary>
    public static string NormalizePath(string path) => FullPath(path.Trim());

    /// <summary>
    /// <paramref name="path"/> made full, with the platform's separators and no trailing separator; a drive or
    /// filesystem root keeps its own. Nothing is trimmed.
    /// </summary>
    internal static string FullPath(string path)
    {
        var full = Path.GetFullPath(path);
        var root = Path.GetPathRoot(full);
        return full.Length > root?.Length ? full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) : full;
    }

    /// <summary>Standard output of a read-only git command, or null when it fails.</summary>
    private static string? RunGit(IGitProcess git, string directory, params string[] args) =>
        RunGitOutput(git, directory, args) is (true, var output) ? output : null;

    /// <summary>Whether a read-only git command succeeded, and its standard output without carriage returns either way.</summary>
    private static (bool Ok, string Output) RunGitOutput(IGitProcess git, string directory, params string[] args)
    {
        var result = git.Run(directory, args);
        if (!result.Started)
        {
            throw new StoreException(result.StartError is Win32Exception ? "git was not found on the PATH" : "git could not be started", result.StartError);
        }

        return (result.ExitCode == 0, result.Output.Replace("\r", string.Empty, StringComparison.Ordinal));
    }
}
