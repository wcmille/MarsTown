namespace MarsTown.Farm.Plots;

/// <summary>
/// Squarified treemap (Bruls, Huizing, van Wijk; research R2). The weights must already be in the order
/// wanted (largest first); the result has one rectangle per weight, in the same order, filling the area.
/// </summary>
public static class Treemap
{
    public static IReadOnlyList<PlotRect> Layout(IReadOnlyList<double> weights, PlotRect area)
    {
        var rects = new PlotRect[weights.Count];
        var total = weights.Sum();
        if (weights.Count == 0 || total <= 0 || area.Area <= 0)
        {
            return rects;
        }

        var scale = area.Area / total;
        var free = area;
        var row = new List<int>();
        for (var i = 0; i < weights.Count; i++)
        {
            if (weights[i] <= 0)
            {
                rects[i] = new PlotRect(free.X, free.Y, 0, 0);
                continue;
            }

            var side = Math.Min(free.Width, free.Height);
            if (row.Count == 0 || Worst(row, i, weights, scale, side) <= Worst(row, null, weights, scale, side))
            {
                row.Add(i);
                continue;
            }

            free = PlaceRow(row, weights, scale, free, rects);
            row.Clear();
            row.Add(i);
        }

        if (row.Count > 0)
        {
            PlaceRow(row, weights, scale, free, rects);
        }

        return rects;
    }

    /// <summary>The worst aspect ratio of the row (plus <paramref name="extra"/>) laid along a side of length <paramref name="side"/>.</summary>
    private static double Worst(List<int> row, int? extra, IReadOnlyList<double> weights, double scale, double side)
    {
        var areas = row.Select(i => weights[i] * scale).ToList();
        if (extra is { } e)
        {
            areas.Add(weights[e] * scale);
        }

        var sum = areas.Sum();
        var sideSquared = side * side;
        var sumSquared = sum * sum;
        return Math.Max(sideSquared * areas.Max() / sumSquared, sumSquared / (sideSquared * areas.Min()));
    }

    /// <summary>Lays the row along the shorter side of <paramref name="free"/> and returns what is left.</summary>
    private static PlotRect PlaceRow(List<int> row, IReadOnlyList<double> weights, double scale, PlotRect free, PlotRect[] rects)
    {
        if (free.Width <= 0 || free.Height <= 0)
        {
            foreach (var i in row)
            {
                rects[i] = new PlotRect(free.X, free.Y, 0, 0);
            }

            return free;
        }

        var sum = row.Sum(i => weights[i] * scale);
        if (free.Width >= free.Height)
        {
            var width = sum / free.Height;
            var y = free.Y;
            foreach (var i in row)
            {
                var height = weights[i] * scale / width;
                rects[i] = new PlotRect(free.X, y, width, height);
                y += height;
            }

            return new PlotRect(free.X + width, free.Y, Math.Max(0, free.Width - width), free.Height);
        }

        var rowHeight = sum / free.Width;
        var x = free.X;
        foreach (var i in row)
        {
            var width = weights[i] * scale / rowHeight;
            rects[i] = new PlotRect(x, free.Y, width, rowHeight);
            x += width;
        }

        return new PlotRect(free.X, free.Y + rowHeight, free.Width, Math.Max(0, free.Height - rowHeight));
    }
}
