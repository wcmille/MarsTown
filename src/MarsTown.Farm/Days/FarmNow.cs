using MarsTown.Farm.Plots;
using MarsTown.Store;

namespace MarsTown.Farm.Days;

/// <summary>The farm as it stands, read only: for the map and for <see cref="NewDay.CurrentFarm"/>.</summary>
public static class FarmNow
{
    /// <summary>The farm area on the map: square, like the farm's tiles.</summary>
    public static PlotRect MapArea { get; } = new(0, 0, 400, 400);

    /// <summary>
    /// The current report's farm: stale when the report is flagged or old or the latest Start new day failed
    /// (<paramref name="events"/> null means no events), empty with no report. Never throws for a missing report (FR-009).
    /// </summary>
    public static FarmView Read(string repoRoot, IReportReader reader, IGameEvents? events, IClock clock, PlotRect area, Func<string, bool>? fileExists = null)
    {
        var report = reader.Read(NewDay.ReportFolder(repoRoot));
        var today = DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);
        var lastDayFailed = events?.LatestNewDay()?.Event == GameEvent.NewDayFailed;
        var exists = fileExists ?? (path => File.Exists(Path.Combine(repoRoot, path)));
        return FarmDeriver.Derive(report, FarmDeriver.FarmStateOf(report, today, lastDayFailed), area, exists);
    }
}
