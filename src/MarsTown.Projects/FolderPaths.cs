namespace MarsTown.Projects;

/// <summary>How MarsTown tells that two paths name one project folder.</summary>
public static class FolderPaths
{
    /// <summary>
    /// True when <paramref name="a"/> and <paramref name="b"/> are the same full path, without a trailing separator,
    /// ignoring case. A path <see cref="Path.GetFullPath(string)"/> refuses throws as it does; callers decide what a blank
    /// or invalid path means.
    /// </summary>
    public static bool Same(string a, string b) =>
        string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(a)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(b)), StringComparison.OrdinalIgnoreCase);
}
