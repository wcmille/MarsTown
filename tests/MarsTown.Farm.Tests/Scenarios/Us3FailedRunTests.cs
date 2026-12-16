using MarsTown.Farm.Days;
using MarsTown.Farm.Plots;
using MarsTown.Farm.Sols;
using MarsTown.Farm.Tests.Harness;

namespace MarsTown.Farm.Tests.Scenarios;

public sealed class Us3FailedRunTests : IDisposable
{
    private readonly NewDayRig rig = new();

    [Fact]
    public async Task A_failing_run_keeps_the_old_report_marks_stale_and_does_not_advance()
    {
        rig.WithReport().WithSnapshots(1, 2, 3);
        var before = File.ReadAllText(Path.Combine(rig.Report.Folder, "hotspots.md"));
        rig.CodeMetrics.Result = RunResult.Failure("exit code 1");

        var outcome = await rig.Commander();

        Assert.Equal(NewDayResult.FailedCodeMetrics, outcome.Result);
        Assert.Equal(before, File.ReadAllText(Path.Combine(rig.Report.Folder, "hotspots.md")));
        var farm = rig.Day.CurrentFarm();
        Assert.Equal(FarmState.Stale, farm.State);
        Assert.Equal(2, farm.Plots.Count);
        Assert.Equal(3, SolCounter.Current(rig.Root));
        Assert.False(File.Exists(rig.SnapshotPath(4)));
        Assert.Equal(0, rig.Tests.Calls);
        Assert.Contains(outcome.Messages, m => m.Contains("CodeMetrics run failed", StringComparison.Ordinal) && m.Contains("exit code 1", StringComparison.Ordinal));
        var failed = Assert.Single(rig.Events.Events);
        Assert.Equal(GameEvent.NewDayFailed, failed.Event);
        Assert.Equal("exit code 1", failed.Reason);
    }

    [Fact]
    public async Task A_later_success_clears_the_stale_mark_and_advances_by_one()
    {
        rig.WithReport().WithSnapshots(1, 2, 3);
        rig.CodeMetrics.Result = RunResult.Failure("exit code 1");
        await rig.Commander();
        Assert.Equal(FarmState.Stale, rig.Day.CurrentFarm().State);

        rig.CodeMetrics.Result = RunResult.Success;
        var outcome = await rig.Commander();

        Assert.Equal(NewDayResult.StartedOk, outcome.Result);
        Assert.Equal(4, SolCounter.Current(rig.Root));
        Assert.Equal(FarmState.Fresh, rig.Day.CurrentFarm().State);
    }

    [Fact]
    public async Task A_runner_that_throws_is_a_failure()
    {
        rig.WithReport();
        rig.CodeMetrics.Throws = new InvalidOperationException("py not found");

        var outcome = await rig.Commander();

        Assert.Equal(NewDayResult.FailedCodeMetrics, outcome.Result);
        Assert.Contains(outcome.Messages, m => m.Contains("py not found", StringComparison.Ordinal));
        Assert.Equal(FarmState.Stale, rig.Day.CurrentFarm().State);
        Assert.False(rig.Day.IsRunning);
    }

    [Fact]
    public async Task A_runner_that_times_out_is_a_failure()
    {
        rig.WithReport();
        rig.CodeMetrics.Throws = new TimeoutException("CodeMetrics ran longer than 30 minutes");

        var outcome = await rig.Commander();

        Assert.Equal(NewDayResult.FailedCodeMetrics, outcome.Result);
        Assert.Equal(0, SolCounter.Current(rig.Root));
    }

    [Fact]
    public async Task With_no_report_ever_the_farm_is_empty_after_a_failed_or_reportless_day()
    {
        Assert.Equal(FarmState.Empty, rig.Day.CurrentFarm().State);

        rig.CodeMetrics.Result = RunResult.Failure("exit code 2");
        Assert.Equal(NewDayResult.FailedCodeMetrics, (await rig.Commander()).Result);
        Assert.Equal(FarmState.Empty, rig.Day.CurrentFarm().State);

        rig.CodeMetrics.Result = RunResult.Success;
        var outcome = await rig.Commander();

        Assert.Equal(NewDayResult.FailedCodeMetrics, outcome.Result);
        Assert.Contains(outcome.Messages, m => m.Contains("no report", StringComparison.Ordinal));
        var farm = rig.Day.CurrentFarm();
        Assert.Equal(FarmState.Empty, farm.State);
        Assert.Equal("no data", farm.Label);
    }

    public void Dispose() => rig.Dispose();
}
