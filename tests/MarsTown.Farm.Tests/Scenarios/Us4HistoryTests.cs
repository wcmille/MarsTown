using System.Text.RegularExpressions;
using MarsTown.Farm.Days;
using MarsTown.Farm.Plots;
using MarsTown.Farm.Sols;
using MarsTown.Farm.Tests.Harness;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Farm.Tests.Scenarios;

public sealed partial class Us4HistoryTests : IDisposable
{
    private readonly NewDayRig rig = new NewDayRig().WithReport();

    private List<(int Sol, string Date)> Listed() =>
        [.. SnapshotStore.List(SnapshotStore.Folder(rig.Root)).Select(sol =>
        {
            using var doc = rig.ReadSnapshot(sol);
            return (doc.RootElement.GetProperty("sol").GetInt32(), doc.RootElement.GetProperty("date").GetString()!);
        })];

    [Fact]
    public async Task Three_good_days_give_three_snapshots_in_sol_order_with_dates()
    {
        for (var day = 0; day < 3; day++)
        {
            Assert.Equal(NewDayResult.StartedOk, (await rig.Commander()).Result);
            rig.Clock.Advance(TimeSpan.FromDays(1));
        }

        Assert.Equal([(1, "2026-12-16"), (2, "2026-12-17"), (3, "2026-12-18")], Listed());
    }

    [Fact]
    public async Task A_failed_day_between_two_good_ones_leaves_no_snapshot_and_no_gap()
    {
        await rig.Commander();
        rig.Clock.Advance(TimeSpan.FromDays(1));
        rig.CodeMetrics.Result = RunResult.Failure("exit code 1");
        await rig.Commander();
        rig.Clock.Advance(TimeSpan.FromDays(1));
        rig.CodeMetrics.Result = RunResult.Success;
        await rig.Commander();

        Assert.Equal([(1, "2026-12-16"), (2, "2026-12-18")], Listed());
    }

    [Fact]
    public async Task In_a_real_repo_the_snapshot_is_untracked_and_nothing_is_committed()
    {
        using var repo = new FixtureRepo();
        var head = FixtureRepo.Git(repo.MainPath, "rev-parse", "HEAD");
        var report = new FakeReportFolder(Path.Combine(repo.MainPath, FarmSettings.ReportFolder));
        report.File("src/A.cs", cx: 10, line: 90).Write();
        var day = new NewDay(
            repo.MainPath,
            new NewDayPorts(new FakeCodeMetricsRunner(), new Report.ReportReader(), new FakeFastTestRunner(), new FakePermissionGate(), new FakeColonySource(), new FakeGameEvents(), new TestClock()),
            new PlotRect(0, 0, 100, 100));

        Assert.Equal(NewDayResult.StartedOk, (await day.StartAsync("commander", CancellationToken.None)).Result);

        Assert.True(File.Exists(Path.Combine(repo.MainPath, "snapshots", "sol-0001.json")));
        Assert.Contains("?? snapshots/", FixtureRepo.Git(repo.MainPath, "status", "--porcelain", "--untracked-files=normal"), StringComparison.Ordinal);
        Assert.Equal(head, FixtureRepo.Git(repo.MainPath, "rev-parse", "HEAD"));
        Assert.Equal("1", FixtureRepo.Git(repo.MainPath, "rev-list", "--count", "--all"));
    }

    [Fact]
    public void The_library_source_runs_no_git_commit_merge_or_push()
    {
        var source = Path.Combine(RepoRoot(), "src", "MarsTown.Farm");
        var offenders = Directory.EnumerateFiles(source, "*.cs", SearchOption.AllDirectories)
            .Where(f => RunsGitWrite(File.ReadAllText(f)))
            .Select(Path.GetFileName)
            .ToList();

        Assert.True(Directory.EnumerateFiles(source, "*.cs", SearchOption.AllDirectories).Any());
        Assert.Empty(offenders);
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "MarsTown.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("MarsTown.sln not found above the test folder");
    }

    /// <summary>A command line such as <c>"git commit</c>, or a file that starts git and names a write command as an argument.</summary>
    private static bool RunsGitWrite(string text) =>
        GitCommandLine().IsMatch(text) || (text.Contains("\"git\"", StringComparison.Ordinal) && GitArgument().IsMatch(text));

    [GeneratedRegex("git\\s+(commit|merge|push)\\b")]
    private static partial Regex GitCommandLine();

    [GeneratedRegex("\"(commit|merge|push)\"")]
    private static partial Regex GitArgument();

    public void Dispose() => rig.Dispose();
}
