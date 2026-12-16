using System.Globalization;
using System.Text.RegularExpressions;

namespace MarsTown.Farm.Report;

/// <summary>Reads <c>summary.md</c> and <c>hotspots.md</c> of a CodeMetrics output folder; never the HTML.</summary>
public sealed partial class ReportReader : IReportReader
{
    public CodeReport? Read(string reportFolder)
    {
        var summaryPath = Path.Combine(reportFolder, "summary.md");
        if (!File.Exists(summaryPath))
        {
            return null;
        }

        var match = RunLine().Match(File.ReadAllText(summaryPath));
        if (!match.Success)
        {
            return null;
        }

        var runDate = DateTime.ParseExact(match.Groups["date"].Value, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        return new CodeReport(runDate, match.Groups["commit"].Value, false, [], []);
    }

    [GeneratedRegex(@"^Run (?<date>\d{4}-\d{2}-\d{2} \d{2}:\d{2}), commit `(?<commit>[^`]*)`", RegexOptions.Multiline)]
    private static partial Regex RunLine();
}
