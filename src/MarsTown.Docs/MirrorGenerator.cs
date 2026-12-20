using System.Text;

namespace MarsTown.Docs;

/// <summary>
/// Writes the HTML mirror of each documentation tree under a docs folder: pages whose bytes differ from the fresh
/// output are written, others are left as they are, and orphaned mirror pages are deleted (plan A10).
/// </summary>
public sealed class MirrorGenerator(IMarkdownConverter converter)
{
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    internal static readonly IEqualityComparer<PageId> PageComparer =
        OperatingSystem.IsWindows() ? CaseInsensitivePageIdComparer.Instance : EqualityComparer<PageId>.Default;

    public MirrorGenerator()
        : this(new MarkdownConverter())
    {
    }

    public GenerateResult Generate(string docsRoot)
    {
        var pages = DocsFolder.Pages(docsRoot);
        var known = pages.ToHashSet(PageComparer);
        var written = new List<PageId>();
        var unchanged = new List<PageId>();
        var warnings = new List<LinkWarning>();
        foreach (var page in pages)
        {
            var links = new LinkRewriter(page, known, file => File.Exists(Path.Combine(docsRoot, file)));
            var html = Utf8NoBom.GetBytes(Render(page, File.ReadAllText(page.SourceFile(docsRoot)), links));
            warnings.AddRange(links.Warnings);
            (WriteIfChanged(page.MirrorFile(docsRoot), html) ? written : unchanged).Add(page);
        }

        var removed = DocsFolder.MirrorPages(docsRoot).Where(page => !known.Contains(page)).ToList();
        foreach (var orphan in removed)
        {
            File.Delete(orphan.MirrorFile(docsRoot));
        }

        return new GenerateResult(written, unchanged, removed, warnings);
    }

    private string Render(PageId page, string markdown, LinkRewriter links)
    {
        var fallbackTitle = page.Path.Value[(page.Path.Value.LastIndexOf('/') + 1)..];
        return MirrorPage.Render(
            MirrorPage.TitleOf(markdown, fallbackTitle),
            SourceHash.Of(markdown),
            converter.ToBody(markdown, links.Rewrite, links.RewriteImage));
    }

    private static bool WriteIfChanged(string file, byte[] html)
    {
        if (File.Exists(file) && File.ReadAllBytes(file).AsSpan().SequenceEqual(html))
        {
            return false;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllBytes(file, html);
        return true;
    }

    private sealed class CaseInsensitivePageIdComparer : IEqualityComparer<PageId>
    {
        public static readonly CaseInsensitivePageIdComparer Instance = new();

        public bool Equals(PageId? x, PageId? y)
        {
            if (ReferenceEquals(x, y))
            {
                return true;
            }

            if (x is null || y is null)
            {
                return false;
            }

            return string.Equals(x.Tree, y.Tree, StringComparison.OrdinalIgnoreCase)
                && string.Equals(x.Path.Value, y.Path.Value, StringComparison.OrdinalIgnoreCase);
        }

        public int GetHashCode(PageId obj) =>
            HashCode.Combine(
                StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Tree),
                StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Path.Value));
    }
}
