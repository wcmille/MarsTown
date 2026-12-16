using MarsTown.Farm.Sols;
using MarsTown.Farm.Tests.Harness;

namespace MarsTown.Farm.Tests.Scenarios;

public sealed class Us2TestResultsTests : IDisposable
{
    private readonly NewDayRig rig = new NewDayRig().WithReport();

    [Fact]
    public void No_snapshot_gives_null()
    {
        Assert.Null(new TestResultsReader().Latest(rig.Root));
    }

    [Fact]
    public async Task The_latest_snapshot_gives_its_results_as_of_its_sol_and_date()
    {
        rig.Tests.Result = TestRunResult.Ran([new TestOutcome("T1", TestColor.Green)]);
        await rig.Commander();
        rig.Clock.Advance(TimeSpan.FromDays(1));
        rig.Tests.Result = TestRunResult.Ran([new TestOutcome("T2", TestColor.Green), new TestOutcome("T1", TestColor.Red)]);
        await rig.Commander();

        var latest = new TestResultsReader().Latest(rig.Root);

        Assert.NotNull(latest);
        Assert.Equal(2, latest.Sol);
        Assert.Equal("2026-12-17", latest.Date);
        Assert.Equal(TestResults.Ran, latest.Status);
        Assert.False(latest.Unreadable);
        Assert.Equal([new TestOutcome("T1", TestColor.Red), new TestOutcome("T2", TestColor.Green)], latest.Results);
    }

    [Fact]
    public async Task An_unreadable_run_is_reported_as_unreadable_never_as_passing()
    {
        rig.Tests.Result = TestRunResult.Unreadable("no TRX file");
        await rig.Commander();

        var latest = new TestResultsReader().Latest(rig.Root);

        Assert.NotNull(latest);
        Assert.True(latest.Unreadable);
        Assert.Equal(TestResults.UnreadableStatus, latest.Status);
        Assert.Empty(latest.Results);
    }

    [Fact]
    public void A_snapshot_of_a_newer_version_is_unavailable()
    {
        rig.WithSnapshots(1);
        File.WriteAllText(rig.SnapshotPath(1), """{"snapshot_version":2,"sol":1,"date":"2026-12-16","tests":{"status":"ran","results":[]}}""");

        Assert.Null(new TestResultsReader().Latest(rig.Root));
    }

    public void Dispose() => rig.Dispose();
}
