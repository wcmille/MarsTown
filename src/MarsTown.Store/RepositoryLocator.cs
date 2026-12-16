using System.ComponentModel;
using System.Diagnostics;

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

        var paths = RunGit(directory, "rev-parse", "--path-format=absolute", "--git-common-dir", "--show-toplevel");
        if (paths is null || paths.Split('\n', StringSplitOptions.RemoveEmptyEntries) is not [var commonDir, var topLevel])
        {
            throw new RepositoryNotFoundException();
        }

        var branch = RunGit(directory, "symbolic-ref", "--short", "-q", "HEAD")?.Trim();
        return new RepositoryInfo(
            NormalizePath(commonDir),
            NormalizePath(topLevel),
            string.IsNullOrEmpty(branch) ? RepositoryInfo.DetachedBranch : branch);
    }

    /// <summary>An absolute path with the platform's separators and no trailing separator.</summary>
    public static string NormalizePath(string path)
    {
        var full = Path.GetFullPath(path.Trim());
        var root = Path.GetPathRoot(full);
        return full.Length > root?.Length ? full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) : full;
    }

    /// <summary>Standard output of a read-only git command, or null when it fails.</summary>
    private static string? RunGit(string directory, params string[] args)
    {
        var start = new ProcessStartInfo("git")
        {
            WorkingDirectory = directory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var arg in args)
        {
            start.ArgumentList.Add(arg);
        }

        try
        {
            using var process = Process.Start(start) ?? throw new StoreException("git could not be started");
            var error = process.StandardError.ReadToEndAsync();
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            _ = error.Result;
            return process.ExitCode == 0 ? output.Replace("\r", string.Empty, StringComparison.Ordinal) : null;
        }
        catch (Win32Exception e)
        {
            throw new StoreException("git was not found on the PATH", e);
        }
    }
}
