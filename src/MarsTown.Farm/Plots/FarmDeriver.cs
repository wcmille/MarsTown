using MarsTown.Farm.Report;

namespace MarsTown.Farm.Plots;

/// <summary>Derives the farm from a report: plots sized by complexity, states by coverage, laid out as a treemap.</summary>
public static class FarmDeriver
{
    public const string NoComplexityLabel = "no complexity";

    public const string NoDataLabel = "no data";

    public const string StaleLabel = "stale";

    /// <summary>The farm for <paramref name="report"/> in <paramref name="area"/>; <paramref name="fileExists"/> (repo-relative path) drops gone files.</summary>
    public static FarmView Derive(CodeReport? report, FarmState state, PlotRect area, Func<string, bool>? fileExists = null)
    {
        if (report is null)
        {
            return new FarmView(FarmState.Empty, LabelOf(FarmState.Empty), null, [], []) { Area = area };
        }

        var exists = fileExists ?? (_ => true);
        var candidates = Candidates(report);
        var gone = candidates.Where(c => !exists(c.Path)).Select(c => c.Path).Order(StringComparer.Ordinal).ToList();
        var plots = Group([.. candidates.Where(c => exists(c.Path))]);
        var rects = Treemap.Layout([.. plots.Select(p => p.Weight)], area);
        return new FarmView(state, LabelOf(state), report, [.. plots.Select((p, i) => p with { Rect = rects[i] })], gone) { Area = area };
    }

    /// <summary>
    /// Empty with no report; stale when the report carries the STALE flag, ran more than
    /// <see cref="FarmSettings.StaleAfterDays"/> days before <paramref name="today"/>, or the last Start new day failed.
    /// </summary>
    public static FarmState FarmStateOf(CodeReport? report, DateOnly today, bool lastDayFailed = false)
    {
        if (report is null)
        {
            return FarmState.Empty;
        }

        var age = today.DayNumber - DateOnly.FromDateTime(report.RunDate).DayNumber;
        return report.FlaggedStale || age > FarmSettings.StaleAfterDays || lastDayFailed ? FarmState.Stale : FarmState.Fresh;
    }

    private static string? LabelOf(FarmState state) => state switch
    {
        FarmState.Empty => NoDataLabel,
        FarmState.Stale => StaleLabel,
        _ => null,
    };

    /// <summary>The state for a line coverage figure (FR-017); no figure is not measured (FR-005).</summary>
    public static PlotState StateOf(double? lineCoverage) => lineCoverage switch
    {
        null => PlotState.NotMeasured,
        < FarmSettings.BrokenBelowPercent => PlotState.Broken,
        < FarmSettings.HealthyFromPercent => PlotState.Struggling,
        _ => PlotState.Healthy,
    };

    /// <summary>One plot per file, hotspot rows first; a not-measured row for a path already listed is ignored.</summary>
    private static List<Plot> Candidates(CodeReport report)
    {
        var plots = new Dictionary<string, Plot>(StringComparer.Ordinal);
        foreach (var file in report.Files)
        {
            plots.TryAdd(file.Path, ToPlot(file.Path, file.Cx, StateOf(file.LineCoverage)));
        }

        foreach (var file in report.NotMeasured)
        {
            plots.TryAdd(file.Path, ToPlot(file.Path, file.Cx, PlotState.NotMeasured));
        }

        return [.. Ordered(plots.Values)];
    }

    private static Plot ToPlot(string path, int? cx, PlotState state)
    {
        var measured = cx is > 0;
        var label = measured ? Path.GetFileName(path) : NoComplexityLabel;
        return new Plot(path, label, measured ? cx!.Value : 1, state, default, []);
    }

    /// <summary>Groups plots under the small-plot fraction of the total weight into one plot, when there are two or more.</summary>
    private static List<Plot> Group(List<Plot> plots)
    {
        var limit = plots.Sum(p => p.Weight) * FarmSettings.SmallPlotFraction;
        var small = plots.Where(p => p.Weight < limit).ToList();
        if (small.Count < 2)
        {
            return plots;
        }

        var members = small.Select(p => p.Path).Order(StringComparer.Ordinal).ToList();
        var group = new Plot($"group:{small.Count}", $"{small.Count} small files", small.Sum(p => p.Weight), Worst(small), default, members);
        return [.. Ordered(plots.Except(small).Append(group))];
    }

    /// <summary>The worst member state: broken, then struggling, then healthy; not measured only when all are.</summary>
    private static PlotState Worst(List<Plot> members)
    {
        var measured = members.Where(p => p.State != PlotState.NotMeasured).Select(p => p.State).ToList();
        if (measured.Count == 0)
        {
            return PlotState.NotMeasured;
        }

        return measured.Contains(PlotState.Broken) ? PlotState.Broken
            : measured.Contains(PlotState.Struggling) ? PlotState.Struggling
            : PlotState.Healthy;
    }

    private static IEnumerable<Plot> Ordered(IEnumerable<Plot> plots) =>
        plots.OrderByDescending(p => p.Weight).ThenBy(p => p.Path, StringComparer.Ordinal);
}
