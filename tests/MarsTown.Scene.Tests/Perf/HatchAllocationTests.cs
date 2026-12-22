namespace MarsTown.Scene.Tests.Perf;

/// <summary>Hatching runs per stale polygon per frame: it draws what the old LINQ algorithm drew and allocates only its result.</summary>
public sealed class HatchAllocationTests
{
    public static TheoryData<Point2[], int> Polygons() => new()
    {
        { [new(0, 0), new(10, 0), new(10, 10), new(0, 10)], 5 },
        { [new(20, 0), new(40, 10), new(20, 20), new(0, 10)], 10 },
        { [new(-37, -12), new(55, -40), new(91, 33), new(4, 71), new(-50, 20)], 6 },
        { [new(3, 3), new(203, 103), new(3, 203)], 6 },
        { [new(0, 0), new(0, 0), new(7, 1), new(7, 1), new(1, 9)], 1 },
        { [new(-300, 0), new(0, -150), new(300, 0), new(0, 150)], 7 },
        { [new(5, 5), new(6, 5), new(6, 6)], 6 },
    };

    [Theory]
    [MemberData(nameof(Polygons))]
    public void Lines_match_the_old_algorithm(Point2[] polygon, int spacing) =>
        Assert.Equal(OldLines(polygon, spacing), Hatch.Lines(polygon, spacing));

    [Fact]
    public void A_large_polygon_allocates_no_more_than_a_list_of_its_lines()
    {
        Point2[] polygon = [new(-300, 0), new(0, -150), new(300, 0), new(0, 150)];
        IReadOnlyList<(Point2, Point2)> lines = [];

        var bytes = Allocations.Of(() => lines = Hatch.Lines(polygon, Hatch.Spacing));
        var list = Allocations.Of(() =>
        {
            var grown = new List<(Point2, Point2)>();
            for (var i = 0; i < lines.Count; i++)
            {
                grown.Add(default);
            }
        });

        Assert.True(bytes <= list, $"{bytes} bytes for {lines.Count} lines; a list of them takes {list}");
    }

    /// <summary>The algorithm as it was before it was made allocation-free, kept to prove the output is unchanged.</summary>
    private static List<(Point2, Point2)> OldLines(IReadOnlyList<Point2> polygon, int spacing)
    {
        var sums = polygon.Select(p => p.X + p.Y).ToList();
        var lines = new List<(Point2, Point2)>();
        var first = (int)Math.Floor((double)sums.Min() / spacing) + 1;
        for (var c = first * spacing; c < sums.Max(); c += spacing)
        {
            var crossings = OldCrossings(polygon, c).OrderBy(p => p.X).ToList();
            if (crossings.Count >= 2)
            {
                lines.Add((OldOnLine(crossings[0], c), OldOnLine(crossings[^1], c)));
            }
        }

        return lines;
    }

    private static IEnumerable<(double X, double Y)> OldCrossings(IReadOnlyList<Point2> polygon, int c)
    {
        for (var i = 0; i < polygon.Count; i++)
        {
            var a = polygon[i];
            var b = polygon[(i + 1) % polygon.Count];
            double sa = a.X + a.Y - c, sb = b.X + b.Y - c;
            if (sa * sb > 0 || sa == sb)
            {
                continue;
            }

            var t = sa / (sa - sb);
            yield return (a.X + (t * (b.X - a.X)), a.Y + (t * (b.Y - a.Y)));
        }
    }

    private static Point2 OldOnLine((double X, double Y) p, int c)
    {
        var x = (int)Math.Round(p.X, MidpointRounding.AwayFromZero);
        return new Point2(x, c - x);
    }
}
