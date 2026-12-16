namespace MarsTown.Docs;

/// <summary>
/// The identity of a page: its path relative to its tree, with <c>/</c> separators and no extension
/// (<c>overview</c>, <c>agents/hodor</c>). Case and spaces are kept.
/// </summary>
public sealed record PagePath(string Value)
{
    public const string SourceExtension = ".md";

    public const string MirrorExtension = ".html";

    /// <summary>The page for a file path relative to a tree root, or null if it is not a Markdown file.</summary>
    public static PagePath? FromSourceFile(string relativeToTree) => FromFile(relativeToTree, SourceExtension);

    /// <summary>The page for a mirror file path relative to a mirror tree root, or null if it is not HTML.</summary>
    public static PagePath? FromMirrorFile(string relativeToTree) => FromFile(relativeToTree, MirrorExtension);

    /// <summary>The path with the platform's separators.</summary>
    public string NativePath => Value.Replace('/', System.IO.Path.DirectorySeparatorChar);

    public override string ToString() => Value;

    private static PagePath? FromFile(string relativeToTree, string extension)
    {
        var path = relativeToTree.Replace('\\', '/');
        if (!path.EndsWith(extension, StringComparison.OrdinalIgnoreCase) || path.Length == extension.Length)
        {
            return null;
        }

        return new PagePath(path[..^extension.Length]);
    }
}

/// <summary>A page of a named tree (<c>wiki</c> or <c>style-guide</c>).</summary>
public sealed record PageId(string Tree, PagePath Path)
{
    public const string MirrorFolder = "html";

    /// <summary>The Markdown file relative to the docs folder, for messages: <c>wiki/a/b.md</c>.</summary>
    public string SourceName => $"{Tree}/{Path.Value}{PagePath.SourceExtension}";

    /// <summary>The mirror file relative to the docs folder, for messages: <c>html/wiki/a/b.html</c>.</summary>
    public string MirrorName => $"{MirrorFolder}/{Tree}/{Path.Value}{PagePath.MirrorExtension}";

    public string SourceFile(string docsRoot) =>
        System.IO.Path.Combine(docsRoot, Tree, Path.NativePath + PagePath.SourceExtension);

    public string MirrorFile(string docsRoot) =>
        System.IO.Path.Combine(docsRoot, MirrorFolder, Tree, Path.NativePath + PagePath.MirrorExtension);
}
