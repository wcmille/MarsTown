namespace MarsTown.Farm.Plots;

/// <summary>
/// Turns a farm into a draw list of plain shapes (research R3), so states differ by shape, not only color (FR-004):
/// healthy plots have dense rows of upright stems with leaves, struggling plots sparse ones, broken plots weeds and
/// diagonal cracks and no stems, not-measured plots a hatch of parallel diagonal lines and a "not measured" label.
/// </summary>
public static class FarmDrawList
{
    public const string Crops = "crops";
    public const string SparseCrops = "sparse_crops";
    public const string WeedsCracks = "weeds_cracks";
    public const string Fallow = "fallow";
    public const string NotMeasuredLabel = "not measured";

    private const double DenseStep = 12;
    private const double StemHeight = 8;
    private const double LabelHeight = 14;
    private const double HatchStep = 16;

    /// <summary>A label's inset from its plot's top corner, in area units.</summary>
    internal const double Inset = 4;

    private static readonly DrawColor HealthyPane = new(46, 125, 50);
    private static readonly DrawColor HealthyStem = new(200, 240, 160);
    private static readonly DrawColor StrugglingPane = new(150, 150, 50);
    private static readonly DrawColor StrugglingStem = new(245, 245, 200);
    private static readonly DrawColor BrokenPane = new(160, 40, 40);
    private static readonly DrawColor Weed = new(70, 15, 15);
    private static readonly DrawColor Crack = new(240, 220, 220);
    private static readonly DrawColor FallowPane = new(120, 120, 120);
    private static readonly DrawColor Hatch = new(170, 170, 170);

    /// <summary>An empty farm's one fallow slab over the whole <paramref name="area"/> (008 D5).</summary>
    public static DrawRect FallowSlab(PlotRect area) => new(area, FallowPane, Fallow);

    public static IReadOnlyList<DrawItem> From(FarmView farm)
    {
        var items = new List<DrawItem>();
        if (farm.Label is { } label)
        {
            items.Add(new DrawLabel(farm.Area.X, farm.Area.Y, label));
        }

        foreach (var plot in farm.Plots)
        {
            items.AddRange(ForPlot(plot));
        }

        return items;
    }

    /// <summary>The items of one plot, in drawing order: its pane first, then its label and its pattern.</summary>
    public static IReadOnlyList<DrawItem> ForPlot(Plot plot)
    {
        ArgumentNullException.ThrowIfNull(plot);
        var items = new List<DrawItem>();
        var r = plot.Rect;
        var (fill, pattern) = plot.State switch
        {
            PlotState.Healthy => (HealthyPane, Crops),
            PlotState.Struggling => (StrugglingPane, SparseCrops),
            PlotState.Broken => (BrokenPane, WeedsCracks),
            _ => (FallowPane, Fallow),
        };
        items.Add(new DrawRect(r, fill, pattern));
        items.Add(new DrawLabel(r.X + Inset, r.Y + Inset, plot.Label));
        var field = new PlotRect(r.X + 4, r.Y + LabelHeight + 4, r.Width - 8, r.Height - LabelHeight - 8);
        switch (plot.State)
        {
            case PlotState.Healthy:
                AddCrops(items, field, DenseStep, HealthyStem);
                break;
            case PlotState.Struggling:
                AddCrops(items, field, DenseStep * 2, StrugglingStem);
                break;
            case PlotState.Broken:
                AddWeedsAndCracks(items, field);
                break;
            default:
                AddHatch(items, field);

                // At the plot's far corner (the lowest point on the map), so it never sits on the file name at the top corner.
                items.Add(new DrawLabel(r.X + Math.Max(4, r.Width - 4), r.Y + Math.Max(LabelHeight + 4, r.Height - 4), NotMeasuredLabel));
                break;
        }

        return items;
    }

    /// <summary>Rows of upright stems, each with a leaf triangle on top, every <paramref name="step"/> across and down.</summary>
    private static void AddCrops(List<DrawItem> items, PlotRect field, double step, DrawColor color)
    {
        foreach (var (x, y) in Grid(field, step, StemHeight + 4))
        {
            items.Add(new DrawLine(x, y + StemHeight, x, y + 3, color));
            items.Add(new DrawTriangle(x - 3, y + 3, x + 3, y + 3, x, y, color));
        }
    }

    /// <summary>Low weed triangles and a zigzag of diagonal crack lines across the glass.</summary>
    private static void AddWeedsAndCracks(List<DrawItem> items, PlotRect field)
    {
        foreach (var (x, y) in Grid(field, DenseStep * 1.5, 6))
        {
            items.Add(new DrawTriangle(x - 5, y + 6, x + 5, y + 6, x, y + 1, Weed));
        }

        if (field.Width <= 0 || field.Height <= 0)
        {
            return;
        }

        (double X, double Y)[] zigzag = [(0.15, 0.15), (0.45, 0.5), (0.3, 0.7), (0.85, 0.9)];
        for (var i = 0; i + 1 < zigzag.Length; i++)
        {
            items.Add(new DrawLine(
                field.X + (zigzag[i].X * field.Width),
                field.Y + (zigzag[i].Y * field.Height),
                field.X + (zigzag[i + 1].X * field.Width),
                field.Y + (zigzag[i + 1].Y * field.Height),
                Crack));
        }
    }

    /// <summary>
    /// The fallow texture of a not-measured plot (008 FR-025): parallel diagonal lines, so it differs from crops, weeds and
    /// cracks, and from a plain slab, without color or text.
    /// </summary>
    private static void AddHatch(List<DrawItem> items, PlotRect field)
    {
        if (field.Width <= 0 || field.Height <= 0)
        {
            return;
        }

        for (var c = HatchStep; c < field.Width + field.Height; c += HatchStep)
        {
            // The part of the line x + y = c (from the field's corner) inside the field.
            var (x1, x2) = (Math.Max(0, c - field.Height), Math.Min(field.Width, c));
            if (x2 > x1)
            {
                items.Add(new DrawLine(field.X + x1, field.Y + c - x1, field.X + x2, field.Y + c - x2, Hatch));
            }
        }
    }

    /// <summary>Top-left points of cells <paramref name="step"/> apart whose shape of the given height fits in the field.</summary>
    private static IEnumerable<(double X, double Y)> Grid(PlotRect field, double step, double height)
    {
        for (var y = field.Y; y + height <= field.Y + field.Height; y += step + 4)
        {
            for (var x = field.X + (step / 2); x + 5 <= field.X + field.Width; x += step)
            {
                if (x - 5 >= field.X)
                {
                    yield return (x, y);
                }
            }
        }
    }
}
