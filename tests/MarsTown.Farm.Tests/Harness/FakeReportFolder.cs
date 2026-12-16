using System.Globalization;
using System.Text;

namespace MarsTown.Farm.Tests.Harness;

/// <summary>
/// Writes a CodeMetrics-style <c>summary.md</c> and <c>hotspots.md</c> into a temp folder, in the format of
/// CodeMetrics' <c>metrics/markdown_report.py</c> (header line, coverage age line, Markdown tables).
/// </summary>
public sealed class FakeReportFolder : IDisposable
{
    private readonly List<string[]> hotspots = [];
    private readonly List<string[]> notMeasured = [];

    public FakeReportFolder(string? folder = null)
    {
        Folder = folder ?? Path.Combine(Path.GetTempPath(), "marstown-tests", "report-" + Guid.NewGuid().ToString("N"));
        OwnsFolder = folder is null;
    }

    public string Folder { get; }

    public DateTime RunDate { get; set; } = new(2026, 12, 16, 9, 10, 0);

    public string Commit { get; set; } = "abc1234";

    /// <summary>Commits since coverage was measured; 30 or more gives CodeMetrics' STALE flag.</summary>
    public int CommitsSinceCoverage { get; set; } = 2;

    private bool OwnsFolder { get; }

    /// <summary>Adds a hotspot row; a null figure is written as <c>n/a</c>.</summary>
    public FakeReportFolder File(string path, int cx, double? line, double? branch = 70, double? fast = 60, int loc = 100)
    {
        hotspots.Add([
            (hotspots.Count + 1).ToString(CultureInfo.InvariantCulture), $"`{path}`", "12", Num(loc), Num(cx),
            Pct(branch), Pct(line), Pct(fast), "40", "1", "2", "1", "5", "0", "",
        ]);
        return this;
    }

    /// <summary>Adds a row of the "Not measured" table.</summary>
    public FakeReportFolder NotMeasured(string path, int cx, int loc = 50, string why = "no collector in the tests")
    {
        notMeasured.Add([$"`{path}`", Num(cx), Num(loc), "10", why]);
        return this;
    }

    /// <summary>Writes both files and returns the folder.</summary>
    public string Write()
    {
        Directory.CreateDirectory(Folder);
        System.IO.File.WriteAllText(Path.Combine(Folder, "summary.md"), Summary());
        System.IO.File.WriteAllText(Path.Combine(Folder, "hotspots.md"), Hotspots());
        return Folder;
    }

    public string Summary()
    {
        var text = new StringBuilder();
        Header(text, "Code metrics summary");
        text.AppendLine("## Totals").AppendLine();
        text.AppendLine("| files | LOC |").AppendLine("|---|---|").AppendLine("| 3 | 300 |");
        return text.ToString();
    }

    public string Hotspots()
    {
        var text = new StringBuilder();
        Header(text, "Hotspots");
        text.AppendLine($"## Hotspots (top 40, measured files only)").AppendLine();
        Table(text, ["#", "file", "risk", "LOC", "cx", "br%", "line%", "fast%", "churn", "Ca", "Ce", "LCOM4", "top fn", "fns>=15", "flags"], hotspots);
        text.AppendLine().AppendLine($"## Not measured ({notMeasured.Count} files, most complex first, top 20)").AppendLine();
        Table(text, ["file", "cx", "LOC", "churn", "why"], notMeasured);
        return text.ToString();
    }

    private void Header(StringBuilder text, string title)
    {
        text.AppendLine($"# {title}").AppendLine();
        text.AppendLine(CultureInfo.InvariantCulture, $"Run {RunDate:yyyy-MM-dd HH:mm}, commit `{Commit}` (2026-12-15), csharp.").AppendLine();
        var age = $"Coverage measured {RunDate:yyyy-MM-dd HH:mm} (commit `{Commit}`), {CommitsSinceCoverage} commits before this commit.";
        if (CommitsSinceCoverage >= 30)
        {
            age += " STALE (>= 30 commits): coverage may not match the code; files added since are listed as not measured.";
        }

        text.AppendLine(age).AppendLine();
        text.AppendLine("How to read:").AppendLine("- a note with a | pipe and n/a in it").AppendLine();
    }

    private static void Table(StringBuilder text, string[] headers, List<string[]> rows)
    {
        text.AppendLine("| " + string.Join(" | ", headers) + " |");
        text.AppendLine("|" + string.Join("|", headers.Select(_ => "---")) + "|");
        foreach (var row in rows)
        {
            text.AppendLine("| " + string.Join(" | ", row.Select(c => c.Replace("|", "\\|", StringComparison.Ordinal))) + " |");
        }
    }

    private static string Num(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Pct(double? value) => value is { } v ? v.ToString("0", CultureInfo.InvariantCulture) : "n/a";

    public void Dispose()
    {
        if (OwnsFolder && Directory.Exists(Folder))
        {
            Directory.Delete(Folder, recursive: true);
        }
    }
}
