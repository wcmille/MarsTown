namespace MarsTown.Docs;

public enum LinkWarningKind
{
    MissingPage,
    MissingImage,
}

/// <summary>A link from a page to a Markdown page that does not exist, or an image whose file does not exist.</summary>
public sealed record LinkWarning(PageId Page, string Target, LinkWarningKind Kind = LinkWarningKind.MissingPage)
{
    public string Line => Kind == LinkWarningKind.MissingImage
        ? $"WARN {Page.SourceName}: image file not found: {Target}"
        : $"WARN {Page.SourceName}: link to a missing page: {Target}";
}

/// <summary>What <see cref="MirrorGenerator"/> did.</summary>
public sealed record GenerateResult(
    IReadOnlyList<PageId> Written,
    IReadOnlyList<PageId> Unchanged,
    IReadOnlyList<PageId> Removed,
    IReadOnlyList<LinkWarning> Warnings)
{
    /// <summary>One line per page written, per orphaned page removed and per broken-link warning.</summary>
    public IReadOnlyList<string> Lines =>
    [
        .. Written.Select(p => $"wrote {p.MirrorName}"),
        .. Removed.Select(p => $"removed {p.MirrorName}"),
        .. Warnings.Select(w => w.Line),
    ];
}

public enum ProblemReason
{
    Missing,
    Stale,
    Orphaned,
}

/// <summary>One page that fails the check, and why.</summary>
public sealed record CheckProblem(PageId Page, ProblemReason Reason)
{
    public const string FixCommand = "docs-mirror generate";

    public string Line => Reason switch
    {
        ProblemReason.Missing => $"FAIL {Page.SourceName}: no HTML page (run: {FixCommand})",
        ProblemReason.Stale => $"FAIL {Page.SourceName}: HTML is stale: its Markdown changed (run: {FixCommand})",
        _ => $"FAIL {Page.SourceName}: HTML page has no Markdown file (run: {FixCommand})",
    };
}

/// <summary>The problems found by <see cref="MirrorChecker"/>, ordered by tree, path and reason.</summary>
public sealed record CheckResult(IReadOnlyList<CheckProblem> Problems)
{
    public bool Passed => Problems.Count == 0;

    public IReadOnlyList<string> Lines => [.. Problems.Select(p => p.Line)];
}
