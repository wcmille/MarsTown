namespace MarsTown.Scene.Tests.Performance;

/// <summary>S3: the turned views' draw order keeps the order it always gave, cycles included.</summary>
public sealed class DrawOrderingTests
{
    [Fact]
    public void The_order_is_the_one_the_first_draw_order_gave_for_random_relations_with_cycles()
    {
        var random = new Random(20261222);
        for (var round = 0; round < 300; round++)
        {
            var items = Enumerable.Range(0, random.Next(0, 14)).Select(i => new Node(i)).ToList();
            var density = random.NextDouble();
            var relation = new bool[items.Count, items.Count];
            for (var a = 0; a < items.Count; a++)
            {
                for (var b = 0; b < items.Count; b++)
                {
                    relation[a, b] = random.NextDouble() < density * 0.5;
                }
            }

            bool Before(Node a, Node b) => relation[a.Id, b.Id];

            Assert.Equal(FirstDrawOrder(items, Before), DrawOrdering.FarthestFirst(items, Before));
        }
    }

    [Fact]
    public void Ordering_n_objects_asks_whether_one_is_before_another_at_most_n_squared_times()
    {
        // The worst case of the first order: each object stands behind every object after it in the list.
        const int n = 60;
        var items = Enumerable.Range(0, n).Select(i => new Node(i)).ToList();
        var asked = 0;

        var ordered = DrawOrdering.FarthestFirst(items, (a, b) =>
        {
            asked++;
            return a.Id > b.Id;
        });

        Assert.Equal(Enumerable.Range(0, n).Reverse(), ordered.Select(o => o.Id));
        Assert.InRange(asked, 0, n * n);
    }

    /// <summary>The draw order as SceneBuilder first wrote it (before S3), kept here as the reference.</summary>
    private static List<Node> FirstDrawOrder(List<Node> items, Func<Node, Node, bool> before)
    {
        var sorted = items.ToList();
        var ordered = new List<Node>(sorted.Count);
        while (sorted.Count > 0)
        {
            var next = sorted.FirstOrDefault(o => !sorted.Any(other => other != o && before(other, o))) ?? sorted[0];
            sorted.Remove(next);
            ordered.Add(next);
        }

        return ordered;
    }

    private sealed record Node(int Id);
}
