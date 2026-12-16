using MarsTown.Farm.Days;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Farm.Tests.Scenarios;

public sealed class GameEventsTests : IDisposable
{
    private readonly FixtureRepo repo = new();

    private ColonyStore Store() => new(RepositoryLocator.Locate(repo.MainPath), new TestClock());

    [Fact]
    public void An_empty_store_has_no_new_day()
    {
        Assert.Null(new StoreGameEvents(Store()).LatestNewDay());
    }

    [Fact]
    public void A_day_is_stored_as_a_farm_progress_report_by_MarsTown_and_read_back()
    {
        var events = new StoreGameEvents(Store());

        events.Record(new GameEvent(GameEvent.NewDayOk, 4, null, "Sol 4 begins."));

        var row = Assert.Single(Store().History(new HistoryFilter()).Rows);
        Assert.Equal("progress", row["kind"]!.GetValue<string>());
        Assert.Equal("commander", row["actor"]!.GetValue<string>());
        Assert.Equal("MarsTown", row["agent"]!.GetValue<string>());
        Assert.Equal("farm", row["place_type"]!.GetValue<string>());
        Assert.Equal("Sol 4 begins.", row["message"]!.GetValue<string>());
        Assert.Equal("new_day_ok", row["detail"]!["event"]!.GetValue<string>());
        Assert.Equal(4, row["detail"]!["sol"]!.GetValue<int>());
        Assert.Equal(new GameEvent(GameEvent.NewDayOk, 4, null, "Sol 4 begins."), events.LatestNewDay());
    }

    [Fact]
    public void The_latest_new_day_event_wins_and_other_reports_are_ignored()
    {
        var events = new StoreGameEvents(Store());
        events.Record(new GameEvent(GameEvent.NewDayOk, 1, null, "Sol 1 begins."));
        events.Record(new GameEvent(GameEvent.NewDayFailed, null, "exit code 1", "The CodeMetrics run failed."));
        Store().Report("""{"template_version":1,"actor":"agent","agent":"Wright","kind":"progress","place_type":"farm","message":"pruning","detail":{"event":"new_day_ok"}}""");

        Assert.Equal(new GameEvent(GameEvent.NewDayFailed, null, "exit code 1", "The CodeMetrics run failed."), events.LatestNewDay());
    }

    [Fact]
    public void A_test_run_is_stored_as_a_version_2_test_result_by_the_game()
    {
        new StoreGameEvents(Store()).RecordTestResult(new TestResultEvent(4, true, [new TestOutcome("T1", TestColor.Red), new TestOutcome("T3", TestColor.Green)]));

        var row = Assert.Single(Store().History(new HistoryFilter { Kind = "test_result" }).Rows);
        Assert.Equal("commander", row["actor"]!.GetValue<string>());
        Assert.Equal("MarsTown", row["agent"]!.GetValue<string>());
        Assert.Equal(
            """{"source":"game","outcome":"ok","sol":4,"results":[{"test":"T1","result":"red"},{"test":"T3","result":"green"}]}""",
            row["detail"]!.ToJsonString());
    }

    [Fact]
    public void An_unreadable_run_is_stored_with_no_results_and_the_store_accepts_it()
    {
        new StoreGameEvents(Store()).RecordTestResult(new TestResultEvent(2, false, []));

        var row = Assert.Single(Store().History(new HistoryFilter { Kind = "test_result" }).Rows);
        Assert.Equal("""{"source":"game","outcome":"unreadable","sol":2,"results":[]}""", row["detail"]!.ToJsonString());
    }

    public void Dispose() => repo.Dispose();
}
