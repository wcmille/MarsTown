namespace MarsTown.Aliens;

/// <summary>
/// The work of one projection, for the cost tests: each alien or Floyd a lookup of the fold or of the site grouping
/// looks at counts one visit. Counting never changes the colony.
/// </summary>
internal sealed class FoldCost
{
    public long Visits { get; private set; }

    public void Visit() => Visits++;

    public void Visit(int count) => Visits += count;
}
