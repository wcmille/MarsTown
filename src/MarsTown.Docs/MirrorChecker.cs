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
        var known = pages.ToHashSet();
        var problems = pages
            .Where(page => !File.Exists(page.MirrorFile(docsRoot)))
            .Select(page => new CheckProblem(page, ProblemReason.Missing))
            .Concat(DocsFolder.MirrorPages(docsRoot)
                .Where(page => !known.Contains(page))
                .Select(page => new CheckProblem(page, ProblemReason.Orphaned)))
            .OrderBy(p => p.Page.Tree, StringComparer.Ordinal)
            .ThenBy(p => p.Page.Path.Value, StringComparer.Ordinal)
            .ThenBy(p => p.Reason)
            .ToList();
        return new CheckResult(problems);
    }
}
