using MarsTown.Farm.Adapters;
using MarsTown.Farm.Days;
using MarsTown.Farm.Plots;
using MarsTown.Farm.Tests.Harness;
using MarsTown.Store;

namespace MarsTown.Farm.Tests.Scenarios;

/// <summary>
/// T037 (009 T020): the adapters to feature 009 over a real colony store in a temp folder (no git): the tracked tests
/// and the lost-alien closer, and one Start new day through them.
/// </summary>
public sealed class AlienAdaptersTests : IDisposable
{
    private readonly NewDayRig rig = new NewDayRig().WithReport();
    private readonly ColonyStore store;

    public AlienAdaptersTests()
    {
        var common = Path.Combine(rig.Root, "store");
        Directory.CreateDirectory(common);
        store = new ColonyStore(new RepositoryInfo(common, Path.Combine(common, "W1"), "b1"), rig.Clock);
    }

    public void Dispose() => rig.Dispose();

    private void Report(string json)
    {
        rig.Clock.Advance(TimeSpan.FromSeconds(1));
        Assert.IsType<ReportStored>(store.Report(json));
    }

    private void FloydReports(string bugsJson, int count) => Report(
        $$$"""{"template_version":2,"actor":"agent","agent":"Floyd","kind":"bug_found","detail":{"count":{{{count}}},"bugs":{{{bugsJson}}}}}""");

    private int Closes() => store.History(new HistoryFilter { Kind = "alien_closed" }).Rows.Count;

    [Fact]
    public void The_tracked_tests_adapter_gives_the_tests_of_the_active_aliens_in_the_store()
    {
        FloydReports("""[{"id":"B1","description":"d","test":"N.C.Open"},{"id":"B2","description":"d"}]""", 2);
        Report("""{"template_version":2,"actor":"agent","agent":"Floyd","kind":"test_result","detail":{"source":"agent","outcome":"ok","results":[{"test":"N.C.Red","result":"red"}]}}""");

        var tracked = new TrackedTestsAdapter(store).TrackedTests();

        Assert.Equal(["N.C.Open", "N.C.Red"], tracked.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void The_closer_adapter_closes_the_lost_aliens_in_the_store()
    {
        FloydReports("""[{"id":"B1","description":"d"}]""", 1);
        new StoreGameEvents(store).RecordTestResult(new TestResultEvent(1, true, []));

        new LostAlienCloserAdapter(store, rig.Clock).Close();

        Assert.Equal(1, Closes());
    }

    [Fact]
    public async Task A_day_through_the_adapters_records_a_new_red_test_and_closes_a_lost_alien()
    {
        FloydReports("""[{"id":"B1","description":"d"}]""", 1);
        rig.Tests.Result = TestRunResult.Ran([new TestOutcome("N.C.New", TestColor.Red), new TestOutcome("N.C.Pass", TestColor.Green)]);
        var day = new NewDay(
            rig.Root,
            new NewDayPorts(rig.CodeMetrics, rig.Reader, rig.Tests, rig.Gate, rig.Colony, new StoreGameEvents(store), rig.Clock)
            {
                Tracked = new TrackedTestsAdapter(store),
                Closer = new LostAlienCloserAdapter(store, rig.Clock),
            },
            new PlotRect(0, 0, 300, 200));

        var outcome = await day.StartAsync("commander", CancellationToken.None);

        Assert.Equal(NewDayResult.StartedOk, outcome.Result);
        var run = store.History(new HistoryFilter { Kind = "test_result" }).Rows.Single();
        Assert.Equal("""[{"test":"N.C.New","result":"red"}]""", run["detail"]!["results"]!.ToJsonString());
        Assert.Equal(1, Closes());
        Assert.Contains("N.C.New", new TrackedTestsAdapter(store).TrackedTests());
    }

    [Fact]
    public void A_full_capped_event_of_the_longest_names_is_accepted_by_the_store()
    {
        var results = Enumerable.Range(0, NewDay.MaxRecordedResults)
            .Select(i => new TestOutcome($"{i:D3}" + new string('n', NewDay.MaxTestNameLength - 3), TestColor.Green))
            .ToList();

        new StoreGameEvents(store).RecordTestResult(new TestResultEvent(1, true, results));

        Assert.Single(store.History(new HistoryFilter { Kind = "test_result" }).Rows);
    }
}
