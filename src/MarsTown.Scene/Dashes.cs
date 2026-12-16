namespace MarsTown.Scene;

/// <summary>Splits a dashed line into the whole-pixel segments that are drawn.</summary>
public static class Dashes
{
    public const int On = 4;
    public const int Off = 3;

    public static IReadOnlyList<(Point2 From, Point2 To)> Segments(Point2 from, Point2 to)
    {
        double dx = to.X - from.X, dy = to.Y - from.Y;
        var length = Math.Sqrt((dx * dx) + (dy * dy));
        var segments = new List<(Point2, Point2)>();
        for (double start = 0; start < length; start += On + Off)
        {
            segments.Add((At(start), At(Math.Min(start + On, length))));
        }

        return segments;

        Point2 At(double distance) => new(
            from.X + (int)Math.Round(dx * distance / length, MidpointRounding.AwayFromZero),
            from.Y + (int)Math.Round(dy * distance / length, MidpointRounding.AwayFromZero));
    }
}
