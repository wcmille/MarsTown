using MarsTown.Farm.Days;
using MarsTown.Farm.Sols;
using MarsTown.Farm.Tests.Harness;

namespace MarsTown.Farm.Tests.Scenarios;

public sealed class Us2NewDayTests : IDisposable
{
    private readonly NewDayRig rig = new NewDayRig().WithReport();

    [Fact]
    public async Task At_sol_three_a_commander_day_runs_once_rereads_and_writes_sol_four()
    {
        rig.WithSnapshots(1, 2, 3);
        rig.CodeMetrics.OnRun = () => rig.Report.File("src/C.cs", cx: 20, line: 85).Write();

        var outcome = await rig.Commander();

        Assert.Equal(NewDayResult.StartedOk, outcome.Result);
        Assert.Equal(4, outcome.Sol);
        Assert.Equal(1, rig.CodeMetrics.Calls);
        Assert.Equal(4, SolCounter.Current(rig.Root));
        using var snapshot = rig.ReadSnapshot(4);
        var paths = snapshot.RootElement.GetProperty("farm").GetProperty("plots").EnumerateArray().Select(p => p.GetProperty("path").GetString());
        Assert.Contains("src/C.cs", paths);
        Assert.Equal("2026-12-16", snapshot.RootElement.GetProperty("date").GetString());
    }

    [Fact]
    public async Task The_first_day_is_sol_one()
    {
        var outcome = await rig.Commander();

        Assert.Equal(NewDayResult.StartedOk, outcome.Result);
        Assert.Equal(1, outcome.Sol);
        Assert.True(File.Exists(rig.SnapshotPath(1)));
    }

    [Fact]
    public async Task The_fast_tests_run_once_and_their_results_are_stored_in_the_snapshot()
    {
        rig.WithSnapshots(1, 2, 3);
        rig.Tests.Result = TestRunResult.Ran([new TestOutcome("T1", TestColor.Red), new TestOutcome("T2", TestColor.Green)]);

        await rig.Commander();

        Assert.Equal(1, rig.Tests.Calls);
        using var snapshot = rig.ReadSnapshot(4);
        var tests = snapshot.RootElement.GetProperty("tests");
        Assert.Equal("ran", tests.GetProperty("status").GetString());
        Assert.Equal(
            ["T1:red", "T2:green"],
            tests.GetProperty("results").EnumerateArray().Select(r => $"{r.GetProperty("name").GetString()}:{r.GetProperty("outcome").GetString()}"));
    }

    [Fact]
    public async Task A_test_run_that_cannot_run_is_unreadable_and_the_day_still_advances()
    {
        rig.WithSnapshots(1, 2, 3);
        rig.Tests.Result = TestRunResult.Unreadable("no TRX file");

        var outcome = await rig.Commander();

        Assert.Equal(NewDayResult.StartedOk, outcome.Result);
        Assert.Equal(4, SolCounter.Current(rig.Root));
        using var snapshot = rig.ReadSnapshot(4);
        Assert.Equal("unreadable", snapshot.RootElement.GetProperty("tests").GetProperty("status").GetString());
        Assert.Contains(outcome.Messages, m => m.Contains("test run failed", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_test_runner_that_throws_is_unreadable_too()
    {
        rig.Tests.Throws = new InvalidOperationException("dotnet missing");

        var outcome = await rig.Commander();

        Assert.Equal(NewDayResult.StartedOk, outcome.Result);
        using var snapshot = rig.ReadSnapshot(1);
        Assert.Equal("unreadable", snapshot.RootElement.GetProperty("tests").GetProperty("status").GetString());
        Assert.Contains(outcome.Messages, m => m.Contains("test run failed", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("watney")]
    [InlineData("Floyd")]
    public async Task Watney_and_a_named_agent_are_refused_and_nothing_runs(string actor)
    {
        rig.WithSnapshots(1, 2, 3);

        var outcome = await rig.Day.StartAsync(actor, CancellationToken.None);

        Assert.Equal(NewDayResult.Refused, outcome.Result);
        Assert.Equal([(actor, "start-new-day")], rig.Gate.Checks);
        Assert.Equal(0, rig.CodeMetrics.Calls);
        Assert.Equal(0, rig.Tests.Calls);
        Assert.Equal(3, SolCounter.Current(rig.Root));
        Assert.False(File.Exists(rig.SnapshotPath(4)));
        Assert.Empty(rig.Events.Events);
    }

    [Fact]
    public async Task A_second_start_while_the_first_runs_is_ignored()
    {
        rig.CodeMetrics.Gate = new TaskCompletionSource();

        var first = rig.Day.StartAsync("commander", CancellationToken.None);
        Assert.True(rig.Day.IsRunning);
        var second = await rig.Day.StartAsync("commander", CancellationToken.None);

        Assert.Equal(NewDayResult.AlreadyRunning, second.Result);
        Assert.Equal(1, rig.CodeMetrics.Calls);
        rig.CodeMetrics.Gate.SetResult();
        Assert.Equal(NewDayResult.StartedOk, (await first).Result);
        Assert.False(rig.Day.IsRunning);
    }

    [Fact]
    public async Task A_snapshot_write_failure_does_not_advance_the_day()
    {
        rig.WithSnapshots(1, 2, 3);
        Directory.CreateDirectory(rig.SnapshotPath(4));

        var outcome = await rig.Commander();

        Assert.Equal(NewDayResult.SnapshotWriteFailed, outcome.Result);
        Assert.Equal(3, SolCounter.Current(rig.Root));
        Assert.Contains(outcome.Messages, m => m.Contains("snapshot", StringComparison.Ordinal));
        Assert.Equal(GameEvent.NewDayFailed, Assert.Single(rig.Events.Events).Event);
    }

    [Fact]
    public async Task Files_gone_from_the_repo_are_listed_in_the_snapshot()
    {
        rig.Gone.Add("src/B.cs");

        await rig.Commander();

        using var snapshot = rig.ReadSnapshot(1);
        Assert.Equal(["src/B.cs"], snapshot.RootElement.GetProperty("gone_files").EnumerateArray().Select(e => e.GetString()));
    }

    [Fact]
    public async Task Success_is_recorded_as_a_game_event_with_the_sol()
    {
        rig.WithSnapshots(1, 2, 3);

        await rig.Commander();

        var recorded = Assert.Single(rig.Events.Events);
        Assert.Equal(GameEvent.NewDayOk, recorded.Event);
        Assert.Equal(4, recorded.Sol);
        Assert.Contains("Sol 4", recorded.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_steps_run_in_order_and_the_snapshot_is_written_before_the_event()
    {
        var snapshotBeforeEvent = false;
        rig.Tests.Result = TestRunResult.Ran([]);
        rig.Events.Log.Add("start");
        rig.Events.OnRecord = _ => snapshotBeforeEvent = File.Exists(rig.SnapshotPath(1));

        await rig.Commander();

        Assert.Equal(["start", "codemetrics", "read", "tests", "event:new_day_ok"], rig.Log);
        Assert.True(snapshotBeforeEvent);
        Assert.Equal(1, rig.Colony.Calls);
    }

    public void Dispose() => rig.Dispose();
}
