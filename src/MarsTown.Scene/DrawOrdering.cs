namespace MarsTown.Scene;

/// <summary>The order of a turned view's objects: farthest first, each drawn over those behind it.</summary>
public static class DrawOrdering
{
    /// <summary>
    /// Takes, again and again, the first item of <paramref name="items"/> that no other item left must be drawn
    /// <paramref name="before"/>; when every item left has one (a cycle), the first item left.
    /// </summary>
    public static List<T> FarthestFirst<T>(IReadOnlyList<T> items, Func<T, T, bool> before)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(before);
        var sorted = items.ToList();
        var ordered = new List<T>(sorted.Count);
        while (sorted.Count > 0)
        {
            var next = sorted.FirstOrDefault(o => !sorted.Any(other => other != o && before(other, o))) ?? sorted[0];
            sorted.Remove(next);
            ordered.Add(next);
        }

        return ordered;
    }
}
