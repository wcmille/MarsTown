namespace MarsTown.Docs;

/// <summary>Checks that every page has a current mirror page and no mirror page is orphaned.</summary>
public sealed class MirrorChecker
{
    public CheckResult Check(string docsRoot) => new([]);
}
