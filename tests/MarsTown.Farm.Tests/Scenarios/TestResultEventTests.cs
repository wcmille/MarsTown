using MarsTown.Farm.Days;
using MarsTown.Farm.Tests.Harness;

namespace MarsTown.Farm.Tests.Scenarios;

public sealed class TestResultEventTests : IDisposable
{
    private readonly NewDayRig rig = new NewDayRig().WithReport();

    [Fact]
    public async Task A_day_records_one_test_result_with_only_the_tracked_tests_after_the_test_run()
    {
        rig.WithSnapshots(1, 2, 3);
        rig.Tracked = new FakeTrackedTests("T1", "T3");
        rig.Tests.Result = TestRunResult.Ran([new TestOutcome("T1", TestColor.Red), new TestOutcome("T2", TestColor.Green), new TestOutcome("T3", TestColor.Green)]);

        await rig.Commander();

        var recorded = Assert.Single(rig.Events.TestResults);
        Assert.Equal(4, recorded.Sol);
        Assert.True(recorded.Readable);
        Assert.Equal([new TestOutcome("T1", TestColor.Red), new TestOutcome("T3", TestColor.Green)], recorded.Results);
        Assert.Equal(["codemetrics", "read", "tests", "event:test_result", "event:new_day_ok"], rig.Log);
    }

    [Fact]
    public async Task The_event_is_recorded_before_the_snapshot_is_written()
    {
        rig.Tracked = new FakeTrackedTests("T1");
        bool? snapshotExisted = null;
        rig.Events.OnTestResult = () => snapshotExisted = File.Exists(rig.SnapshotPath(1));

        await rig.Commander();

        Assert.False(snapshotExisted);
        Assert.True(File.Exists(rig.SnapshotPath(1)));
    }

    [Fact]
    public async Task An_unreadable_run_records_unreadable_with_no_results()
    {
        rig.Tracked = new FakeTrackedTests("T1");
        rig.Tests.Result = TestRunResult.Unreadable("no TRX file");

        await rig.Commander();

        var recorded = Assert.Single(rig.Events.TestResults);
        Assert.False(recorded.Readable);
        Assert.Empty(recorded.Results);
    }

    [Fact]
    public async Task Without_a_tracked_tests_source_the_step_is_skipped_and_the_day_is_unchanged()
    {
        var outcome = await rig.Commander();

        Assert.Equal(NewDayResult.StartedOk, outcome.Result);
        Assert.Empty(rig.Events.TestResults);
    }

    [Fact]
    public async Task A_failed_CodeMetrics_run_records_no_test_result()
    {
        rig.Tracked = new FakeTrackedTests("T1");
        rig.CodeMetrics.Result = RunResult.Failure("exit code 1");

        await rig.Commander();

        Assert.Empty(rig.Events.TestResults);
    }

    public void Dispose() => rig.Dispose();
}
