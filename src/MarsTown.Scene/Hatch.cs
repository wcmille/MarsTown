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

        var (min, max) = (int.MaxValue, int.MinValue);
        for (var i = 0; i < polygon.Count; i++)
        {
            var sum = polygon[i].X + polygon[i].Y;
            (min, max) = (Math.Min(min, sum), Math.Max(max, sum));
        }

        var lines = new List<(Point2, Point2)>();
        var first = (int)Math.Floor((double)min / spacing) + 1;
        for (var c = first * spacing; c < max; c += spacing)
        {
            if (Ends(polygon, c) is { } ends)
            {
                lines.Add((OnLine(ends.Left, c), OnLine(ends.Right, c)));
            }
        }

        return lines;
    }

    /// <summary>The smallest and largest x where the polygon's edges cross x + y = c; null for fewer than two crossings.</summary>
    private static (double Left, double Right)? Ends(IReadOnlyList<Point2> polygon, int c)
    {
        var (count, left, right) = (0, double.PositiveInfinity, double.NegativeInfinity);
        for (var i = 0; i < polygon.Count; i++)
        {
            var a = polygon[i];
            var b = polygon[(i + 1) % polygon.Count];
            double sa = a.X + a.Y - c, sb = b.X + b.Y - c;
            if (sa * sb > 0 || sa == sb)
            {
                continue;
            }

            var x = a.X + (sa / (sa - sb) * (b.X - a.X));
            (count, left, right) = (count + 1, Math.Min(left, x), Math.Max(right, x));
        }

        return count >= 2 ? (left, right) : null;
    }

    /// <summary>Rounds x and keeps the point on the line x + y = c.</summary>
    private static Point2 OnLine(double crossing, int c)
    {
        var x = (int)Math.Round(crossing, MidpointRounding.AwayFromZero);
        return new Point2(x, c - x);
    }
}
