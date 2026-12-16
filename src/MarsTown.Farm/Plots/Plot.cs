namespace MarsTown.Farm.Plots;

/// <summary>How a plot looks, chosen by line coverage (FR-017, data-model.md "Plot.state").</summary>
public enum PlotState
{
    Healthy,
    Struggling,
    Broken,
    NotMeasured,
}

/// <summary>A rectangle in farm coordinates.</summary>
public readonly record struct PlotRect(double X, double Y, double Width, double Height)
{
    public double Area => Width * Height;
}

/// <summary>
/// A farm greenhouse for a file, or for a group of small files (<see cref="Members"/> not empty, path <c>group:N</c>).
/// </summary>
public sealed record Plot(string Path, string Label, double Weight, PlotState State, PlotRect Rect, IReadOnlyList<string> Members);

/// <summary>Fresh (a report, not stale), stale, or empty (no report ever).</summary>
public enum FarmState
{
    Fresh,
    Stale,
    Empty,
}

/// <summary>The derived farm: its state, a label for empty or stale, the plots and the report files gone from the repo.</summary>
public sealed record FarmView(FarmState State, string? Label, Report.CodeReport? Report, IReadOnlyList<Plot> Plots, IReadOnlyList<string> GoneFiles)
{
    /// <summary>The farm area the plots fill.</summary>
    public PlotRect Area { get; init; }
}
