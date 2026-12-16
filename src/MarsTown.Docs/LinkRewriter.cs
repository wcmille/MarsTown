namespace MarsTown.Docs;

/// <summary>
/// Rewrites the relative Markdown links of one page to point at mirror pages (research R4) and records each link
/// whose target is not a page. Absolute, root-relative, anchor-only and non-Markdown links are left unchanged.
/// </summary>
public sealed class LinkRewriter(PageId from, IReadOnlySet<PageId> pages)
{
    private readonly List<LinkWarning> warnings = [];

    public IReadOnlyList<LinkWarning> Warnings => warnings;

    public string Rewrite(string href)
    {
        var hash = href.IndexOf('#');
        var path = hash < 0 ? href : href[..hash];
        var anchor = hash < 0 ? string.Empty : href[hash..];
        if (IsAbsolute(path) || !path.EndsWith(PagePath.SourceExtension, StringComparison.OrdinalIgnoreCase))
        {
            return href;
        }

        if (Resolve(path) is not { } target || !pages.Contains(target))
        {
            warnings.Add(new LinkWarning(from, href));
        }

        return path[..^PagePath.SourceExtension.Length] + PagePath.MirrorExtension + anchor;
    }

    private static bool IsAbsolute(string path) =>
        path.Length == 0 || path.StartsWith('/') || path.Contains(':', StringComparison.Ordinal);

    /// <summary>The page a relative link points at, or null if it leaves the docs folder.</summary>
    private PageId? Resolve(string relative)
    {
        var segments = new List<string> { from.Tree };
        segments.AddRange(from.Path.Value.Split('/')[..^1]);
        foreach (var part in Uri.UnescapeDataString(relative).Replace('\\', '/').Split('/'))
        {
            if (part == "..")
            {
                if (segments.Count == 0)
                {
                    return null;
                }

                segments.RemoveAt(segments.Count - 1);
            }
            else if (part is not ("." or ""))
            {
                segments.Add(part);
            }
        }

        return segments.Count < 2 || PagePath.FromSourceFile(string.Join('/', segments.Skip(1))) is not { } page
            ? null
            : new PageId(segments[0], page);
    }
}
