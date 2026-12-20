using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace MarsTown.Farm.Report;

/// <summary>
/// Reads <c>summary.md</c> and <c>hotspots.md</c> of a CodeMetrics output folder; never the HTML (research R1).
/// Tables are found by the heading above them and read by their header row's column names.
/// </summary>
public sealed partial class ReportReader : IReportReader
{
    public CodeReport? Read(string reportFolder)
    {
        var summary = ReadText(Path.Combine(reportFolder, "summary.md"));
        var match = summary is null ? null : RunLine().Match(summary);
        if (match is not { Success: true })
        {
            return null;
        }

        if (!DateTime.TryParseExact(match.Groups["date"].Value, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var runDate))
        {
            return null;
        }

        var hotspots = ReadText(Path.Combine(reportFolder, "hotspots.md")) ?? string.Empty;
        var lines = hotspots.Replace("\r", string.Empty, StringComparison.Ordinal).Split('\n');
        return new CodeReport(
            runDate,
            match.Groups["commit"].Value,
            StaleFlag().IsMatch(summary!),
            [.. TableAfter(lines, "## Hotspots").Select(ToFile)],
            [.. TableAfter(lines, "## Not measured").Select(ToNotMeasured)]);
    }

    private static string? ReadText(string path)
    {
        try
        {
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static ReportFile ToFile(Dictionary<string, string> row) => new(
        FilePath(row, "file"),
        Whole(row, "LOC") ?? 0,
        Whole(row, "cx"),
        Percent(row, "line%"),
        Percent(row, "br%"),
        Percent(row, "fast%"));

    private static NotMeasuredFile ToNotMeasured(Dictionary<string, string> row) =>
        new(FilePath(row, "file"), Whole(row, "cx"), Whole(row, "LOC") ?? 0, row.GetValueOrDefault("why", string.Empty));

    private static string FilePath(Dictionary<string, string> row, string column) =>
        row.GetValueOrDefault(column, string.Empty).Trim('`');

    private static int? Whole(Dictionary<string, string> row, string column) =>
        int.TryParse(row.GetValueOrDefault(column), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : null;

    private static double? Percent(Dictionary<string, string> row, string column) =>
        double.TryParse(row.GetValueOrDefault(column), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : null;

    /// <summary>The rows of the first table after the heading that starts with <paramref name="heading"/>, keyed by column name.</summary>
    private static IEnumerable<Dictionary<string, string>> TableAfter(string[] lines, string heading)
    {
        var start = Array.FindIndex(lines, l => l.StartsWith(heading, StringComparison.Ordinal));
        if (start < 0)
        {
            yield break;
        }

        var first = Array.FindIndex(lines, start + 1, l => l.StartsWith('|') || l.StartsWith("## ", StringComparison.Ordinal));
        if (first < 0 || !lines[first].StartsWith('|'))
        {
            yield break;
        }

        var headers = Cells(lines[first]);
        for (var i = first + 2; i < lines.Length && lines[i].StartsWith('|'); i++)
        {
            var cells = Cells(lines[i]);
            var row = new Dictionary<string, string>(StringComparer.Ordinal);
            for (var c = 0; c < headers.Count && c < cells.Count; c++)
            {
                row[headers[c]] = cells[c];
            }

            yield return row;
        }
    }

    /// <summary>Splits a table row on unescaped pipes; <c>\|</c> is a pipe inside a cell.</summary>
    private static List<string> Cells(string line)
    {
        var cells = new List<string>();
        var cell = new StringBuilder();
        var body = line.Trim();
        var hasClosingPipe = body.Length > 1 && body[^1] == '|' && TrailingBackslashCount(body, body.Length - 2) % 2 == 0;
        body = body[1..(hasClosingPipe ? body.Length - 1 : body.Length)];
        for (var i = 0; i < body.Length; i++)
        {
            if (body[i] == '\\' && i + 1 < body.Length && body[i + 1] == '|')
            {
                cell.Append('|');
                i++;
            }
            else if (body[i] == '|')
            {
                cells.Add(cell.ToString().Trim());
                cell.Clear();
            }
            else
            {
                cell.Append(body[i]);
            }
        }

        cells.Add(cell.ToString().Trim());
        return cells;
    }

    private static int TrailingBackslashCount(string text, int index)
    {
        var count = 0;
        while (index >= 0 && text[index] == '\\')
        {
            count++;
            index--;
        }

        return count;
    }

    [GeneratedRegex(@"^Run (?<date>\d{4}-\d{2}-\d{2} \d{2}:\d{2}), commit `(?<commit>[^`]*)`", RegexOptions.Multiline)]
    private static partial Regex RunLine();

    [GeneratedRegex(@"STALE \(>= \d+ commits\)")]
    private static partial Regex StaleFlag();
}
