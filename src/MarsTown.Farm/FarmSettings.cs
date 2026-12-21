namespace MarsTown.Farm;

/// <summary>The plan's constants for the farm and sols (plan "Decided thresholds and run details").</summary>
public static class FarmSettings
{
    /// <summary>Line coverage below this percent is broken (FR-017).</summary>
    public const double BrokenBelowPercent = 50;

    /// <summary>Line coverage at or above this percent is healthy; between the two is struggling (FR-017).</summary>
    public const double HealthyFromPercent = 80;

    /// <summary>A report run more than this many days before today is stale.</summary>
    public const int StaleAfterDays = 7;

    /// <summary>Plots under this fraction of the total weight are grouped into one plot.</summary>
    public const double SmallPlotFraction = 0.01;

    /// <summary>A CodeMetrics run that takes longer fails.</summary>
    public static readonly TimeSpan CodeMetricsTimeout = TimeSpan.FromMinutes(30);

    /// <summary>The snapshot folder at the repository root (research R6).</summary>
    public const string SnapshotFolder = "snapshots";

    /// <summary>The folder CodeMetrics writes its Markdown reports to, at the repository root.</summary>
    public const string ReportFolder = "dev_tools";

    /// <summary>The fallback report folder checked when <see cref="ReportFolder"/> has no <c>summary.md</c>.</summary>
    public const string FallbackReportFolder = "metrics";

    /// <summary>The reserved agent name of the game's own work (002 template v2 section 5).</summary>
    public const string GameAgent = Store.GameReport.Agent;

    /// <summary>The permission table's action id for Start new day (003 data-model).</summary>
    public const string StartNewDayAction = "start-new-day";
}
