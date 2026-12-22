using System.Text;

namespace MarsTown.Colony.Sources;

/// <summary>
/// A cheap stamp of what <see cref="GitStateReader"/>'s five git calls read: the write time and length of the
/// repository's HEADs, configs, <c>packed-refs</c>, every loose branch ref and every linked worktree's files. Found by
/// reading the <c>.git</c> entry above the folder, without starting git. Null when it cannot be taken safely (no
/// <c>.git</c> found, an unreadable <c>.git</c> file, a reftable repository): then nothing is cached.
/// </summary>
internal static class GitFingerprint
{
    private static readonly string[] WorktreeFiles = ["HEAD", "gitdir", "locked"];

    public static string? Of(string folder)
    {
        try
        {
            var full = Path.GetFullPath(folder);
            return Directory.Exists(full) && Locate(full) is var (dotGit, gitDir, commonDir) && !Directory.Exists(Path.Combine(commonDir, "reftable"))
                ? Stamp(full, dotGit, gitDir, commonDir)
                : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }

    /// <summary>The <c>.git</c> entry at or above <paramref name="folder"/>, its git folder and the common git folder.</summary>
    private static (string DotGit, string GitDir, string CommonDir)? Locate(string folder)
    {
        for (var dir = new DirectoryInfo(folder); dir is not null; dir = dir.Parent)
        {
            var dotGit = Path.Combine(dir.FullName, ".git");
            if (Directory.Exists(dotGit))
            {
                return (dotGit, dotGit, CommonDir(dotGit));
            }

            if (File.Exists(dotGit))
            {
                var line = File.ReadLines(dotGit).FirstOrDefault()?.Trim();
                if (line is null || !line.StartsWith("gitdir:", StringComparison.Ordinal))
                {
                    return null;
                }

                var gitDir = Path.GetFullPath(Path.Combine(dir.FullName, line["gitdir:".Length..].Trim()));
                return Directory.Exists(gitDir) ? (dotGit, gitDir, CommonDir(gitDir)) : null;
            }
        }

        return null;
    }

    private static string CommonDir(string gitDir)
    {
        var file = Path.Combine(gitDir, "commondir");
        return File.Exists(file)
            ? Path.GetFullPath(Path.Combine(gitDir, File.ReadLines(file).FirstOrDefault()?.Trim() ?? "."))
            : gitDir;
    }

    private static string Stamp(string folder, string dotGit, string gitDir, string commonDir)
    {
        var stamp = new StringBuilder(folder).Append('\n');
        Add(stamp, dotGit);
        foreach (var file in new[] { "HEAD", "config.worktree", "commondir" })
        {
            Add(stamp, Path.Combine(gitDir, file));
        }

        foreach (var file in new[] { "HEAD", "config", "packed-refs" })
        {
            Add(stamp, Path.Combine(commonDir, file));
        }

        var heads = Path.Combine(commonDir, "refs", "heads");
        if (Directory.Exists(heads))
        {
            foreach (var file in Directory.EnumerateFiles(heads, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
            {
                Add(stamp, file);
            }
        }

        var worktrees = Path.Combine(commonDir, "worktrees");
        if (Directory.Exists(worktrees))
        {
            foreach (var worktree in Directory.EnumerateDirectories(worktrees).Order(StringComparer.Ordinal))
            {
                stamp.Append(worktree).Append('\n');
                foreach (var file in WorktreeFiles)
                {
                    Add(stamp, Path.Combine(worktree, file));
                }
            }
        }

        return stamp.ToString();
    }

    private static void Add(StringBuilder stamp, string path)
    {
        var file = new FileInfo(path);
        stamp.Append(path).Append('|');
        if (file.Exists)
        {
            stamp.Append(file.LastWriteTimeUtc.Ticks).Append('|').Append(file.Length);
        }
        else if (Directory.Exists(path))
        {
            stamp.Append('d');
        }
        else
        {
            stamp.Append('-');
        }

        stamp.Append('\n');
    }
}
