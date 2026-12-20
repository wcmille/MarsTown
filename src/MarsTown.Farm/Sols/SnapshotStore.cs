using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using MarsTown.Farm.Plots;

namespace MarsTown.Farm.Sols;

/// <summary>Writes and lists <c>snapshots/sol-NNNN.json</c> files (contracts/snapshot-v1.md). It never commits (FR-012).</summary>
public static partial class SnapshotStore
{
    public const int SnapshotVersion = 1;

    /// <summary>The snapshot folder of a worktree.</summary>
    public static string Folder(string worktreeRoot) => Path.Combine(worktreeRoot, FarmSettings.SnapshotFolder);

    /// <summary>The file name of a sol, four digits.</summary>
    public static string FileName(int sol) => $"sol-{sol:0000}.json";

    /// <summary>The sol numbers of the snapshot files in a folder, in order; none when the folder is missing.</summary>
    public static IReadOnlyList<int> List(string folder)
    {
        if (!Directory.Exists(folder))
        {
            return [];
        }

        var sols = new List<int>();
        foreach (var file in Directory.EnumerateFiles(folder))
        {
            var match = SolFile().Match(Path.GetFileName(file));
            if (match.Success && int.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var sol))
            {
                sols.Add(sol);
            }
        }

        sols.Sort();
        return sols;
    }

    /// <summary>Writes the snapshot through a temp file in the same folder, so a failed write leaves no file; returns the path.</summary>
    public static string Write(string worktreeRoot, Snapshot snapshot)
    {
        var folder = Folder(worktreeRoot);
        var path = Path.Combine(folder, FileName(snapshot.Sol));
        var temp = Path.Combine(folder, $".{FileName(snapshot.Sol)}.{Guid.NewGuid():N}.tmp");
        try
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(temp, Serialize(snapshot), new UTF8Encoding(false));
            File.Move(temp, path, overwrite: true);
            return path;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            TryDelete(temp);
            throw new SnapshotWriteException($"snapshot for sol {snapshot.Sol} could not be written: {e.Message}", e);
        }
    }

    /// <summary>The snapshot JSON: keys in the contract's order, lists sorted, so the same inputs give the same bytes.</summary>
    public static string Serialize(Snapshot snapshot)
    {
        using var stream = new MemoryStream();
        using (var w = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            using var colony = JsonDocument.Parse(snapshot.ColonyJson);
            w.WriteStartObject();
            w.WriteNumber("snapshot_version", SnapshotVersion);
            w.WriteNumber("sol", snapshot.Sol);
            w.WriteString("date", snapshot.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            if (colony.RootElement.ValueKind == JsonValueKind.Object
                && colony.RootElement.TryGetProperty("model_version", out var model) && model.TryGetInt32(out var version))
            {
                w.WriteNumber("model_version", version);
            }
            else
            {
                w.WriteNull("model_version");
            }

            w.WritePropertyName("colony");
            colony.RootElement.WriteTo(w);
            WriteFarm(w, snapshot.Farm);
            WriteTests(w, snapshot.Tests);
            w.WriteStartArray("gone_files");
            foreach (var file in snapshot.Farm.GoneFiles.Order(StringComparer.Ordinal))
            {
                w.WriteStringValue(file);
            }

            w.WriteEndArray();
            w.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray()) + "\n";
    }

    private static void WriteFarm(Utf8JsonWriter w, FarmView farm)
    {
        w.WriteStartObject("farm");
        w.WriteString("state", farm.State.ToString().ToLowerInvariant());
        if (farm.Report is { } report)
        {
            w.WriteStartObject("report");
            w.WriteString("run_date", report.RunDateText);
            w.WriteString("commit", report.Commit);
            w.WriteEndObject();
        }
        else
        {
            w.WriteNull("report");
        }

        w.WriteStartArray("plots");
        foreach (var plot in farm.Plots.OrderByDescending(p => p.Weight).ThenBy(p => p.Path, StringComparer.Ordinal))
        {
            w.WriteStartObject();
            w.WriteString("path", plot.Path);
            w.WriteString("label", plot.Label);
            w.WriteNumber("weight", plot.Weight);
            w.WriteString("state", StateName(plot.State));
            w.WriteStartArray("rect");
            foreach (var value in new[] { plot.Rect.X, plot.Rect.Y, plot.Rect.Width, plot.Rect.Height })
            {
                w.WriteNumberValue(Math.Round(value, 2));
            }

            w.WriteEndArray();
            if (plot.Members.Count > 0)
            {
                w.WriteStartArray("members");
                foreach (var member in plot.Members)
                {
                    w.WriteStringValue(member);
                }

                w.WriteEndArray();
            }

            w.WriteEndObject();
        }

        w.WriteEndArray();
        w.WriteEndObject();
    }

    private static void WriteTests(Utf8JsonWriter w, TestRunResult tests)
    {
        w.WriteStartObject("tests");
        w.WriteString("status", tests.Readable ? TestResults.Ran : TestResults.UnreadableStatus);
        w.WriteStartArray("results");
        foreach (var test in tests.Tests.OrderBy(t => t.Name, StringComparer.Ordinal))
        {
            w.WriteStartObject();
            w.WriteString("name", test.Name);
            w.WriteString("outcome", test.Outcome == TestColor.Red ? "red" : "green");
            w.WriteEndObject();
        }

        w.WriteEndArray();
        w.WriteEndObject();
    }

    /// <summary>The snapshot name of a plot state: <c>healthy</c>, <c>struggling</c>, <c>broken</c>, <c>not_measured</c>.</summary>
    public static string StateName(PlotState state) => state == PlotState.NotMeasured ? "not_measured" : state.ToString().ToLowerInvariant();

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            // Nothing more to do; the temp name starts with a dot and is never read as a snapshot.
        }
        catch (UnauthorizedAccessException)
        {
            // As above.
        }
    }

    [GeneratedRegex(@"^sol-(\d{4,})\.json$")]
    private static partial Regex SolFile();
}
