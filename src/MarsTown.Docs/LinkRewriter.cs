namespace MarsTown.Docs;

/// <summary>
/// Rewrites the relative Markdown links of one page to point at mirror pages (research R4) and records each link
/// whose target is not a page. Absolute, root-relative, anchor-only and non-Markdown links are left unchanged.
/// Relative image paths are rewritten to reach the same file from the mirror page (FR-017); an image file that
/// <paramref name="docsFileExists"/> (given a path relative to the docs folder) does not find is recorded too.
/// </summary>
public sealed class LinkRewriter(PageId from, IReadOnlySet<PageId> pages, Func<string, bool>? docsFileExists = null)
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

    /// <summary>
    /// The image path as seen from the mirror page: up out of <c>html/&lt;tree&gt;/</c> and the page's folders to the
    /// docs folder, then down to the file. Absolute paths are unchanged and not checked.
    /// </summary>
    public string RewriteImage(string src)
    {
        if (IsAbsolute(src))
        {
            return src;
        }

        var docsRelative = DocsRelative(src);
        if (docsFileExists is { } exists && !exists(Uri.UnescapeDataString(docsRelative)))
        {
            warnings.Add(new LinkWarning(from, src, LinkWarningKind.MissingImage));
        }

        var depth = from.Path.Value.Count(c => c == '/') + 2;
        return string.Concat(Enumerable.Repeat("../", depth)) + docsRelative;
    }

    private static bool IsAbsolute(string path) =>
        path.Length == 0 || path.StartsWith('/') || path.Contains(':', StringComparison.Ordinal);

    /// <summary>A path relative to the page's folder as a path relative to the docs folder; it may start with <c>..</c>.</summary>
    private string DocsRelative(string relative) => string.Join('/', DocsSegments(relative, keepAbove: true)!);

    /// <summary>The page a relative link points at, or null if it leaves the docs folder.</summary>
    private PageId? Resolve(string relative) =>
        DocsSegments(Uri.UnescapeDataString(relative), keepAbove: false) is not { Count: >= 2 } segments
            || PagePath.FromSourceFile(string.Join('/', segments.Skip(1))) is not { } page
            ? null
            : new PageId(segments[0], page);

    /// <summary>
    /// The segments, from the docs folder down, of a path relative to the page's folder (<c>/</c> or <c>\</c>, with
    /// <c>.</c> and empty parts skipped). A <c>..</c> above the docs folder is kept as a segment when
    /// <paramref name="keepAbove"/>, else the path has no segments (null).
    /// </summary>
    private List<string>? DocsSegments(string relative, bool keepAbove)
    {
        var segments = new List<string> { from.Tree };
        segments.AddRange(from.Path.Value.Split('/')[..^1]);
        foreach (var part in relative.Replace('\\', '/').Split('/'))
        {
            if (part == ".." && segments.Count > 0 && !(keepAbove && segments[^1] == ".."))
            {
                segments.RemoveAt(segments.Count - 1);
            }
            else if (part == ".." && !keepAbove)
            {
                return null;
            }
            else if (part is not ("." or ""))
            {
                segments.Add(part);
            }
        }

        return segments;
    }
}
