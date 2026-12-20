namespace MarsTown.Scene;

/// <summary>Diagonal hatch lines inside a convex polygon, for marks that must not rely on color (FR-016).</summary>
public static class Hatch
{
    public const int Spacing = 6;

    /// <summary>
    /// The lines x + y = c, for every multiple c of <paramref name="spacing"/> strictly inside the polygon's range of x + y,
    /// clipped to the polygon; each runs from its left end to its right end.
    /// </summary>
    public static IReadOnlyList<(Point2 From, Point2 To)> Lines(IReadOnlyList<Point2> polygon, int spacing)
    {
        ArgumentNullException.ThrowIfNull(polygon);
        ArgumentOutOfRangeException.ThrowIfLessThan(spacing, 1);
        if (polygon.Count < 3)
        {
            return [];
        }

        var sums = polygon.Select(p => p.X + p.Y).ToList();
        var lines = new List<(Point2, Point2)>();
        var first = (int)Math.Floor((double)sums.Min() / spacing) + 1;
        for (var c = first * spacing; c < sums.Max(); c += spacing)
        {
            var crossings = Crossings(polygon, c).OrderBy(p => p.X).ToList();
            if (crossings.Count >= 2)
            {
                lines.Add((OnLine(crossings[0], c), OnLine(crossings[^1], c)));
            }
        }

        return lines;
    }

    private static IEnumerable<(double X, double Y)> Crossings(IReadOnlyList<Point2> polygon, int c)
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

    /// <summary>Rounds x and keeps the point on the line x + y = c.</summary>
    private static Point2 OnLine((double X, double Y) p, int c)
    {
        var x = (int)Math.Round(p.X, MidpointRounding.AwayFromZero);
        return new Point2(x, c - x);
    }
}
