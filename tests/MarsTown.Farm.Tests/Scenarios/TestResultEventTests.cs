using MarsTown.Farm.Days;
using MarsTown.Farm.Tests.Harness;

namespace MarsTown.Farm.Tests.Scenarios;

public sealed class TestResultEventTests : IDisposable
{
    private readonly NewDayRig rig = new NewDayRig().WithReport();

    [Fact]
    public async Task A_day_records_one_test_result_with_the_tracked_tests_after_the_test_run()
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
    public async Task Every_red_result_is_recorded_and_greens_only_for_tracked_tests()
    {
        // 009 research R13, FR-015: a red test with no alien yet must reach the store to become an alien.
        rig.Tracked = new FakeTrackedTests("Tracked.Green");
        rig.Tests.Result = TestRunResult.Ran(
        [
            new TestOutcome("New.Red", TestColor.Red),
            new TestOutcome("Other.Green", TestColor.Green),
            new TestOutcome("Tracked.Green", TestColor.Green),
        ]);

        await rig.Commander();

        Assert.Equal(
            [new TestOutcome("New.Red", TestColor.Red), new TestOutcome("Tracked.Green", TestColor.Green)],
            Assert.Single(rig.Events.TestResults).Results);
    }

    [Fact]
    public async Task Red_results_are_capped_so_the_event_fits_the_report_limit_and_the_cap_is_a_message()
    {
        rig.Tracked = new FakeTrackedTests("Tracked.Red");
        var reds = Enumerable.Range(0, 500).Select(i => new TestOutcome($"Ns.Red{i:D3}." + new string('x', 230), TestColor.Red)).ToList();
        rig.Tests.Result = TestRunResult.Ran([.. reds, new TestOutcome("Tracked.Red", TestColor.Red)]);

        var outcome = await rig.Commander();

        var results = Assert.Single(rig.Events.TestResults).Results;
        Assert.Equal(NewDay.MaxRecordedResults, results.Count);
        Assert.Contains(new TestOutcome("Tracked.Red", TestColor.Red), results);
        Assert.Contains(outcome.Messages, m => m.Contains($"{NewDay.MaxRecordedResults} of 501", StringComparison.Ordinal));
        Assert.True(NewDay.MaxRecordedResults * (256 + 64) < 65536 - 1024);
    }

    [Fact]
    public async Task A_red_test_whose_name_the_store_cannot_hold_is_left_out()
    {
        rig.Tracked = new FakeTrackedTests();
        rig.Tests.Result = TestRunResult.Ran([new TestOutcome(new string('n', 257), TestColor.Red), new TestOutcome("Short.Red", TestColor.Red)]);

        await rig.Commander();

        Assert.Equal([new TestOutcome("Short.Red", TestColor.Red)], Assert.Single(rig.Events.TestResults).Results);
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
