namespace MarsTown.Docs;

/// <summary>
/// Checks that every page has a mirror page and no mirror page is orphaned. Problems are ordered by tree, then path,
/// then reason, so the output is deterministic.
/// </summary>
public sealed class MirrorChecker
{
    public CheckResult Check(string docsRoot)
    {
        var pages = DocsFolder.Pages(docsRoot);
        var known = pages.ToHashSet(MirrorGenerator.PageComparer);
        var problems = pages
            .Select(page => Problem(docsRoot, page))
            .OfType<CheckProblem>()
            .Concat(DocsFolder.MirrorPages(docsRoot)
                .Where(page => !known.Contains(page))
                .Select(page => new CheckProblem(page, ProblemReason.Orphaned)))
            .OrderBy(p => p.Page.Tree, StringComparer.Ordinal)
            .ThenBy(p => p.Page.Path.Value, StringComparer.Ordinal)
            .ThenBy(p => p.Reason)
            .ToList();
        return new CheckResult(problems);
    }

    /// <summary>Missing if the page has no mirror page; stale if the recorded hash is absent or differs. Never file times.</summary>
    private static CheckProblem? Problem(string docsRoot, PageId page)
    {
        var mirror = page.MirrorFile(docsRoot);
        if (!File.Exists(mirror))
        {
            return new CheckProblem(page, ProblemReason.Missing);
        }

        var current = SourceHash.Of(File.ReadAllText(page.SourceFile(docsRoot)));
        return SourceHash.ReadMarker(File.ReadAllText(mirror)) == current
            ? null
            : new CheckProblem(page, ProblemReason.Stale);
    }
}
