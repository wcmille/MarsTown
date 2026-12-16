namespace MarsTown.Docs;

/// <summary>
/// The identity of a page: its path relative to its tree, with <c>/</c> separators and no extension
/// (<c>overview</c>, <c>agents/hodor</c>). Case and spaces are kept.
/// </summary>
public sealed record PagePath(string Value)
{
    public static PagePath? FromSourceFile(string relativeToTree) => throw new NotImplementedException();

    public static PagePath? FromMirrorFile(string relativeToTree) => throw new NotImplementedException();

    public override string ToString() => Value;
}

/// <summary>A page of a named tree (<c>wiki</c> or <c>style-guide</c>).</summary>
public sealed record PageId(string Tree, PagePath Path)
{
    public string SourceName => throw new NotImplementedException();

    public string MirrorName => throw new NotImplementedException();

    public string SourceFile(string docsRoot) => throw new NotImplementedException();

    public string MirrorFile(string docsRoot) => throw new NotImplementedException();
}
