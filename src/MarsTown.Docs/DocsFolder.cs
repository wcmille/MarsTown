namespace MarsTown.Docs;

/// <summary>Finds the pages and mirror pages of the documentation trees under a docs folder.</summary>
public static class DocsFolder
{
    /// <summary>The trees, in output order (FR-001). Other folders, such as <c>lessons</c>, are not mirrored.</summary>
    public static IReadOnlyList<string> Trees { get; } = ["style-guide", "wiki"];

    /// <summary>Every Markdown page of every tree, ordered by tree and then path.</summary>
    public static IReadOnlyList<PageId> Pages(string docsRoot) =>
        Find(docsRoot, tree => Path.Combine(docsRoot, tree), PagePath.FromSourceFile);

    /// <summary>Every HTML page of every mirror tree, ordered by tree and then path.</summary>
    public static IReadOnlyList<PageId> MirrorPages(string docsRoot) =>
        Find(docsRoot, tree => Path.Combine(docsRoot, PageId.MirrorFolder, tree), PagePath.FromMirrorFile);

    private static List<PageId> Find(string docsRoot, Func<string, string> rootOf, Func<string, PagePath?> pageOf)
    {
        var found = new List<PageId>();
        foreach (var tree in Trees)
        {
            var root = rootOf(tree);
            if (!Directory.Exists(root))
            {
                continue;
            }

            found.AddRange(Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
                .Select(file => pageOf(Path.GetRelativePath(root, file)))
                .OfType<PagePath>()
                .OrderBy(page => page.Value, StringComparer.Ordinal)
                .Select(page => new PageId(tree, page)));
        }

        return found;
    }
}
