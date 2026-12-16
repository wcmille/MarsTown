namespace MarsTown.Farm.Report;

/// <summary>
/// The CodeMetrics report as read from its Markdown (data-model.md "Report"): run date and commit from
/// <c>summary.md</c>, the STALE flag, the hotspot files and the "Not measured" files from <c>hotspots.md</c>.
/// </summary>
public sealed record CodeReport(
    DateTime RunDate,
    string Commit,
    bool FlaggedStale,
    IReadOnlyList<ReportFile> Files,
    IReadOnlyList<NotMeasuredFile> NotMeasured)
{
    /// <summary>The run date as the report writes it, <c>yyyy-MM-dd HH:mm</c>.</summary>
    public string RunDateText => RunDate.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture);
}

/// <summary>A hotspot row. A figure of <c>n/a</c>, <c>-</c> or blank is null.</summary>
public sealed record ReportFile(string Path, int Loc, int? Cx, double? LineCoverage, double? BranchCoverage, double? FastCoverage);

/// <summary>A row of the "Not measured" table: no usable coverage figure, with the reason.</summary>
public sealed record NotMeasuredFile(string Path, int? Cx, int Loc, string Reason);
