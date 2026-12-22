namespace MarsTown.Presence;

/// <summary>The file a report names, as a path inside the repository (017 FR-010). Pure: it never touches the disk.</summary>
public static class RepoPath
{
    /// <summary>The longest path that counts.</summary>
    public const int MaxLength = 512;

    /// <summary>
    /// <paramref name="path"/> as a relative path with <c>/</c> separators and no <c>.</c> or <c>..</c> parts; null for
    /// a rooted, drive or UNC path, one that leaves the root, an empty one, one over <see cref="MaxLength"/> characters
    /// and one with a control character.
    /// </summary>
    public static string? Normalize(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || path.Length > MaxLength || path.Any(char.IsControl))
        {
            return null;
        }

        var slashed = path.Replace('\\', '/');
        if (slashed.StartsWith('/') || slashed.Contains(':', StringComparison.Ordinal))
        {
            return null;
        }

        var parts = new List<string>();
        foreach (var part in slashed.Split('/'))
        {
            if (part is "" or ".")
            {
                continue;
            }

            if (part == "..")
            {
                if (parts.Count == 0)
                {
                    return null;
                }

                parts.RemoveAt(parts.Count - 1);
                continue;
            }

            parts.Add(part);
        }

        return parts.Count == 0 ? null : string.Join('/', parts);
    }
}
