using System.Text;

namespace MarsTown.Projects.Discovery;

/// <summary>
/// Lists the git repositories directly under the projects root (contracts/project-discovery.md, FR-005, FR-015).
/// Existence checks only: it never recurses, never follows a link, starts no process and reads no file but the first
/// line of a <c>.git</c> file (at most 512 bytes).
/// </summary>
public static class ProjectDiscovery
{
    private const int GitFileBytes = 512;
    private const string ManifestPath = ".marstown/manifest.json";

    public static DiscoveryResult Discover(string root, IProjectFileSystem fs)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(fs);
        IReadOnlyList<string> children;
        try
        {
            if (!fs.DirectoryExists(root))
            {
                return new DiscoveryResult([], DiscoveryProblem.RootMissing);
            }

            children = fs.ChildDirectories(root);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return new DiscoveryResult([], DiscoveryProblem.RootUnreadable);
        }

        var projects = children
            .Select(child => Inspect(child, Path.GetFileName(Path.TrimEndingDirectorySeparator(child)), fs))
            .OfType<ProjectCandidate>()
            .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(p => p.Name, StringComparer.Ordinal)
            .ToList();
        return new DiscoveryResult(projects, null);
    }

    /// <summary>The candidate at <paramref name="path"/> when it is a direct child of <paramref name="root"/> that passes the rules; null otherwise.</summary>
    public static ProjectCandidate? Check(string root, string path, IProjectFileSystem fs)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(fs);
        if (string.IsNullOrEmpty(path) || !IsPlainAbsolute(path) || !IsPlainAbsolute(root))
        {
            return null;
        }

        var segments = path.TrimEnd('\\', '/').Split('\\', '/');
        if (segments.Any(s => s == "..") || !SafeName(segments[^1]))
        {
            return null;
        }

        string full, parent;
        try
        {
            full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
            parent = Path.GetDirectoryName(full) ?? string.Empty;
        }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }

        if (!string.Equals(parent, Path.TrimEndingDirectorySeparator(Path.GetFullPath(root)), StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return fs.DirectoryExists(full) ? Inspect(full, segments[^1], fs) : null;
    }

    /// <summary>A drive-letter path with no device, UNC or extended prefix and no stream syntax.</summary>
    private static bool IsPlainAbsolute(string path) =>
        path.Length >= 3 && char.IsAsciiLetter(path[0]) && path[1] == ':' && path[2] is '\\' or '/' && path.IndexOf(':', 2) < 0;

    /// <summary>One path segment that is not empty, not a dot folder and has no trailing space or dot (FR-015, D7).</summary>
    private static bool SafeName(string name) =>
        name.Length > 0 && name[0] != '.' && !name.EndsWith(' ') && !name.EndsWith('.') && name.IndexOfAny(['\\', '/', ':']) < 0;

    private static ProjectCandidate? Inspect(string folder, string name, IProjectFileSystem fs)
    {
        try
        {
            if (!SafeName(name) || fs.IsReparsePoint(folder))
            {
                return null;
            }

            var gitPath = Path.Combine(folder, ".git");
            string commonDir;
            bool worktree;
            if (fs.DirectoryExists(gitPath))
            {
                (commonDir, worktree) = (gitPath, false);
            }
            else if (fs.FileExists(gitPath) && GitDir(folder, fs.ReadPrefix(gitPath, GitFileBytes)) is { } gitDir)
            {
                (commonDir, worktree) = (CommonDir(gitDir), true);
            }
            else
            {
                return null;
            }

            return new ProjectCandidate(name, folder, worktree, SetupOf(folder, commonDir, fs));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return null;
        }
    }

    private static ProjectSetup SetupOf(string folder, string commonDir, IProjectFileSystem fs)
    {
        if (!fs.DirectoryExists(Path.Combine(folder, "specs")))
        {
            return ProjectSetup.NoSpecs;
        }

        var manifest = fs.FileExists(Path.Combine(folder, ManifestPath.Replace('/', Path.DirectorySeparatorChar)));
        var database = fs.FileExists(Path.Combine(commonDir, "marstown", "colony.db"));
        return manifest && database ? ProjectSetup.Ready : ProjectSetup.NeedsSetup;
    }

    /// <summary>The folder a <c>gitdir:</c> line points to (relative to the worktree when not absolute); null for any other first line.</summary>
    private static string? GitDir(string folder, byte[] head)
    {
        var line = Encoding.UTF8.GetString(head).Split('\n')[0].Trim();
        if (!line.StartsWith("gitdir:", StringComparison.Ordinal))
        {
            return null;
        }

        var target = line["gitdir:".Length..].Trim();
        return target.Length == 0 ? null : Path.GetFullPath(Path.Combine(folder, target));
    }

    /// <summary>A linked worktree's git folder is <c>&lt;common&gt;/worktrees/&lt;name&gt;</c>; the store sits in the common folder.</summary>
    private static string CommonDir(string gitDir)
    {
        var parent = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(gitDir));
        return parent is not null && string.Equals(Path.GetFileName(parent), "worktrees", StringComparison.OrdinalIgnoreCase)
            ? Path.GetDirectoryName(parent)!
            : gitDir;
    }
}
