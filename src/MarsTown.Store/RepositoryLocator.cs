using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace MarsTown.Store;

/// <summary>
/// Finds the repository and worktree of a directory through git (research R2). It only reads:
/// <c>git rev-parse</c> and <c>git symbolic-ref</c>.
/// </summary>
public static class RepositoryLocator
{
    public static RepositoryInfo Locate(string directory)
    {
        if (!Directory.Exists(directory))
        {
            throw new RepositoryNotFoundException();
        }

        // One git process: HEAD's full name is refs/heads/<branch>, or HEAD when it is detached. Outside a
        // repository it prints nothing; in one with no commit yet it prints the two paths and fails on HEAD.
        var (ok, output) = RunGitOutput(directory, "rev-parse", "--path-format=absolute", "--git-common-dir", "--show-toplevel", "--symbolic-full-name", "HEAD");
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
            branch = RunGit(directory, "symbolic-ref", "--short", "-q", "HEAD")?.Trim();
        }

        return new RepositoryInfo(
            NormalizePath(lines[0]),
            NormalizePath(lines[1]),
            string.IsNullOrEmpty(branch) ? RepositoryInfo.DetachedBranch : branch);
    }

    /// <summary>As <see cref="Locate"/>, but null when the directory is not in a git repository (or does not exist).</summary>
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

    /// <summary>Builds the <see cref="ProcessStartInfo"/> for a read-only git command.</summary>
    internal static ProcessStartInfo CreateGitStartInfo(string directory, params string[] args)
    {
        var start = new ProcessStartInfo("git")
        {
            WorkingDirectory = directory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var arg in args)
        {
            start.ArgumentList.Add(arg);
        }

        return start;
    }

    /// <summary>Standard output of a read-only git command, or null when it fails.</summary>
    private static string? RunGit(string directory, params string[] args) =>
        RunGitOutput(directory, args) is (true, var output) ? output : null;

    /// <summary>Whether a read-only git command succeeded, and its standard output either way.</summary>
    private static (bool Ok, string Output) RunGitOutput(string directory, params string[] args)
    {
        var start = CreateGitStartInfo(directory, args);

        try
        {
            using var process = Process.Start(start) ?? throw new StoreException("git could not be started");
            var error = process.StandardError.ReadToEndAsync();
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            _ = error.Result;
            return (process.ExitCode == 0, output.Replace("\r", string.Empty, StringComparison.Ordinal));
        }
        catch (Win32Exception e)
        {
            throw new StoreException("git was not found on the PATH", e);
        }
    }
}
