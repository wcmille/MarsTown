using MarsTown.Farm.Days;
using MarsTown.Farm.Tests.Harness;

namespace MarsTown.Farm.Tests.Scenarios;

public sealed class LostAlienCloserTests : IDisposable
{
    private readonly NewDayRig rig = new NewDayRig().WithReport();
    private readonly FakeLostAlienCloser closer;

    public LostAlienCloserTests()
    {
        closer = new FakeLostAlienCloser(rig.Log);
        rig.Closer = closer;
        rig.Tracked = new FakeTrackedTests("T1");
    }

    [Fact]
    public async Task A_good_day_closes_lost_aliens_once_after_the_test_result_event()
    {
        await rig.Commander();

        Assert.Equal(1, closer.Calls);
        Assert.Equal(["codemetrics", "read", "tests", "event:test_result", "close", "event:new_day_ok"], rig.Log);
    }

    [Fact]
    public async Task A_failed_day_and_a_refusal_close_nothing()
    {
        rig.CodeMetrics.Result = RunResult.Failure("exit code 1");
        await rig.Commander();
        await rig.Day.StartAsync("watney", CancellationToken.None);

        Assert.Equal(0, closer.Calls);
    }

    [Fact]
    public async Task A_closer_that_throws_does_not_stop_the_day_or_the_snapshot()
    {
        closer.Throws = new InvalidOperationException("alien table locked");

        var outcome = await rig.Commander();

        Assert.Equal(NewDayResult.StartedOk, outcome.Result);
        Assert.True(File.Exists(rig.SnapshotPath(1)));
        Assert.Contains(outcome.Messages, m => m.Contains("alien table locked", StringComparison.Ordinal));
    }

    public void Dispose() => rig.Dispose();
}
