namespace MarsTown.Scene;

/// <summary>The order of a turned view's objects: farthest first, each drawn over those behind it.</summary>
public static class DrawOrdering
{
    /// <summary>
    /// Takes, again and again, the first item of <paramref name="items"/> that no other item left must be drawn
    /// <paramref name="before"/>; when every item left has one (a cycle), the first item left. Each pair is asked once
    /// each way, so n items take n x (n - 1) questions and O(n^2) steps.
    /// </summary>
    public static List<T> FarthestFirst<T>(IReadOnlyList<T> items, Func<T, T, bool> before)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(before);
        var n = items.Count;
        var after = new List<int>[n];
        var waiting = new int[n];
        for (var i = 0; i < n; i++)
        {
            after[i] = [];
            for (var j = 0; j < n; j++)
            {
                if (!ReferenceEquals(items[i], items[j]) && before(items[i], items[j]))
                {
                    after[i].Add(j);
                    waiting[j]++;
                }
            }
        }

        var taken = new bool[n];
        var ordered = new List<T>(n);
        var firstLeft = 0;
        while (ordered.Count < n)
        {
            while (taken[firstLeft])
            {
                firstLeft++;
            }

            var next = Free(taken, waiting, firstLeft) ?? firstLeft;
            taken[next] = true;
            ordered.Add(items[next]);
            foreach (var j in after[next])
            {
                waiting[j]--;
            }
        }

        return ordered;
    }

    /// <summary>The first item left, from <paramref name="from"/> on, that no item left must be drawn before; null if none.</summary>
    private static int? Free(bool[] taken, int[] waiting, int from)
    {
        for (var k = from; k < taken.Length; k++)
        {
            if (!taken[k] && waiting[k] == 0)
            {
                return k;
            }
        }

        return null;
    }
}
