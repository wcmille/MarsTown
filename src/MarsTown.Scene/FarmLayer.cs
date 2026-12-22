namespace MarsTown.Scene;

/// <summary>A point of the farm in the unit square: U across, V down, both 0 to 1.</summary>
public readonly record struct UnitPoint(double U, double V);

/// <summary>What a farm mark is drawn as.</summary>
public enum FarmMarkKind
{
    Pane,
    Line,
    Triangle,
    Label,
}

/// <summary>One mark of the farm (feature 8's draw list in unit coordinates): a pane, a line, a triangle or a label.</summary>
public sealed record FarmMark(FarmMarkKind Kind, EquatableArray<UnitPoint> Points, Rgba Color, string? Text = null)
{
    /// <summary>The plot the mark belongs to (its report path), or null for a mark of the farm itself (008 FR-024).</summary>
    public string? Plot { get; init; }
}

/// <summary>The farm drawn on the map (feature 8): its marks, and a state label such as "stale" or "no data".</summary>
public sealed record FarmLayer(string? Label, EquatableArray<FarmMark> Marks)
{
    /// <summary>True for a stale farm: the map shades its whole footprint and marks it STALE at the top (008 D5).</summary>
    public bool Stale { get; init; }
}
