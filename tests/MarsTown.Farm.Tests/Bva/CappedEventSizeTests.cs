using MarsTown.Farm.Days;
using MarsTown.Farm.Plots;
using MarsTown.Farm.Tests.Harness;
using MarsTown.Store;

namespace MarsTown.Farm.Tests.Bva;

/// <summary>
/// Boundary: a full event at NewDay's caps (MaxRecordedResults results, each name MaxTestNameLength long). NewDay's
/// doc says the cap keeps the event "under the store's 64 KiB report limit"; with a fix commit on each green (009 US6)
/// or with non-ASCII names it did not, so the store rejected the event and Start new day threw.
/// </summary>
public sealed class CappedEventSizeTests : IDisposable
{
    private readonly NewDayRig rig = new NewDayRig().WithReport();
    private readonly ColonyStore store;

    public CappedEventSizeTests()
    {
        var common = Path.Combine(rig.Root, "store");
        Directory.CreateDirectory(common);
        store = new ColonyStore(new RepositoryInfo(common, Path.Combine(common, "W1"), "b1"), rig.Clock);
    }

    public void Dispose() => rig.Dispose();

    private sealed class CleanHead(string commit) : IGitHead
    {
        public GitHead? Read() => new(commit, Clean: true);
    }

    private static string LongestName(int i, char fill = 'n') => $"{i:D3}" + new string(fill, NewDay.MaxTestNameLength - 3);

    // Boundary: 200 untracked reds at the longest name, in characters that take more than one byte once written
    // (the store counts the bytes of the report). The day advances and records the results that fit.
    [Fact]
    public async Task A_day_with_the_most_red_tests_of_the_longest_non_ascii_names_records_what_fits_and_advances()
    {
        rig.Tests.Result = TestRunResult.Ran([.. Enumerable.Range(0, NewDay.MaxRecordedResults).Select(i => new TestOutcome(LongestName(i, '\u00e9'), TestColor.Red))]);
        var day = new NewDay(
            rig.Root,
            new NewDayPorts(rig.CodeMetrics, rig.Reader, rig.Tests, rig.Gate, rig.Colony, new StoreGameEvents(store), rig.Clock)
            {
                Tracked = new FakeTrackedTests("A.Tracked"),
            },
            new PlotRect(0, 0, 300, 200));

        var outcome = await day.StartAsync("commander", CancellationToken.None);

        Assert.Equal(NewDayResult.StartedOk, outcome.Result);
        var recorded = Assert.Single(store.History(new HistoryFilter { Kind = "test_result" }).Rows)["detail"]!["results"]!.AsArray();
        Assert.InRange(recorded.Count, 1, NewDay.MaxRecordedResults - 1);
    }

    // The same boundary through Start new day: the day must advance (FR-008), not throw.
    [Fact]
    public async Task A_day_with_the_most_tracked_green_tests_of_the_longest_names_still_advances()
    {
        var names = Enumerable.Range(0, NewDay.MaxRecordedResults).Select(i => LongestName(i)).ToArray();
        rig.Tests.Result = TestRunResult.Ran([.. names.Select(n => new TestOutcome(n, TestColor.Green))]);
        var day = new NewDay(
            rig.Root,
            new NewDayPorts(rig.CodeMetrics, rig.Reader, rig.Tests, rig.Gate, rig.Colony, new StoreGameEvents(store, new CleanHead(new string('a', 40))), rig.Clock)
            {
                Tracked = new FakeTrackedTests(names),
            },
            new PlotRect(0, 0, 300, 200));

        var outcome = await day.StartAsync("commander", CancellationToken.None);

        Assert.Equal(NewDayResult.StartedOk, outcome.Result);
    }
}
