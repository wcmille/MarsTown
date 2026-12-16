using System.Text.Json;

namespace MarsTown.Farm.Sols;

/// <summary>
/// The last recorded game test run, read from the latest snapshot of this worktree's or the main checkout's copy
/// (features 7 and 9 use it). An unreadable run stays unreadable; a newer snapshot version is unavailable.
/// </summary>
public sealed class TestResultsReader : ITestResults
{
    public TestResults? Latest(string repoRoot)
    {
        var path = LatestSnapshot(repoRoot);
        if (path is null)
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            var root = doc.RootElement;
            if (root.GetProperty("snapshot_version").GetInt32() > SnapshotStore.SnapshotVersion)
            {
                return null;
            }

            var tests = root.GetProperty("tests");
            var status = tests.GetProperty("status").GetString() == TestResults.Ran ? TestResults.Ran : TestResults.UnreadableStatus;
            var results = status == TestResults.Ran
                ? tests.GetProperty("results").EnumerateArray()
                    .Select(r => new TestOutcome(r.GetProperty("name").GetString()!, r.GetProperty("outcome").GetString() == "red" ? TestColor.Red : TestColor.Green))
                    .ToList()
                : [];
            return new TestResults(root.GetProperty("sol").GetInt32(), root.GetProperty("date").GetString()!, status, results);
        }
        catch (Exception e) when (e is IOException or JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            return null;
        }
    }

    /// <summary>The highest sol's file: this worktree's copy if it has one, else the main checkout's.</summary>
    private static string? LatestSnapshot(string repoRoot)
    {
        var own = SnapshotStore.Folder(repoRoot);
        var main = SnapshotStore.Folder(MainCheckout.Root(repoRoot));
        var sol = SnapshotStore.List(own).Concat(SnapshotStore.List(main)).DefaultIfEmpty(0).Max();
        if (sol == 0)
        {
            return null;
        }

        var name = SnapshotStore.FileName(sol);
        return File.Exists(Path.Combine(own, name)) ? Path.Combine(own, name) : Path.Combine(main, name);
    }
}
