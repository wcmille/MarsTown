using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Constraints;

/// <summary>Several writers at once (Edge Cases, research R7): every report is stored, none is lost.</summary>
public sealed class ConcurrencyTests
{
    [Fact]
    public async Task Writers_starting_together_on_a_new_store_all_get_their_reports_stored_while_readers_read()
    {
        const int Writers = 8;
        const int ReportsEach = 25;
        using var s = new ScenarioScript("W1", "W2");
        using var start = new Barrier(Writers + 2);

        var writers = Enumerable.Range(0, Writers).Select(w => Task.Factory.StartNew(() =>
        {
            var store = s.Store(w % 2 == 0 ? "W1" : "W2");
            start.SignalAndWait();
            return Enumerable.Range(0, ReportsEach)
                .Select(i => store.Report(Reports.Make(agent: $"Agent{w}", kind: "progress", message: $"{w}-{i}")))
                .ToList();
        }, TaskCreationOptions.LongRunning)).ToList();
        var readers = Enumerable.Range(0, 2).Select(_ => Task.Factory.StartNew(() =>
        {
            var store = s.Store("main");
            start.SignalAndWait();
            for (var i = 0; i < 20; i++)
            {
                store.AgentsNow();
                store.OnFeature("002-colony-store");
            }
        }, TaskCreationOptions.LongRunning)).ToList();
        await Task.WhenAll(readers);

        var results = (await Task.WhenAll(writers)).SelectMany(r => r).ToList();
        Assert.All(results, r => Assert.IsType<ReportStored>(r));
        var ids = results.Cast<ReportStored>().Select(r => r.EventId).Order().ToList();
        Assert.Equal(Enumerable.Range(1, Writers * ReportsEach).Select(i => (long)i), ids);
        var messages = s.History()["rows"]!.AsArray().Select(r => (string)r!["message"]!).ToHashSet();
        Assert.Equal(Writers * ReportsEach, messages.Count);
    }

    [Fact]
    public void A_reader_that_finds_the_file_before_the_first_writer_wrote_the_schema_sees_an_empty_store()
    {
        using var s = new ScenarioScript("W1");
        Directory.CreateDirectory(Path.GetDirectoryName(s.Repo.DatabasePath)!);
        File.WriteAllBytes(s.Repo.DatabasePath, []);
        var store = s.Store("main");

        JsonAssert.Equal("""{"status":"ok","query":"agents-now","rows":[],"skipped":[]}""", store.AgentsNow().ToJson());
        Assert.Equal("nobody", store.OnFeature("002-colony-store").Answer);
        Assert.Equal("nobody", store.InWorktree(s.Repo.PathOf("W1")).Answer);
        Assert.Empty(store.History(new HistoryFilter()).Rows);
        Assert.Empty(store.SpecStatus(null).Rows);
        Assert.IsType<ReportStored>(s.Store("W1").Report(Reports.Make()));
    }

    [Fact]
    public void Each_writer_sees_its_own_reports_in_order()
    {
        using var s = new ScenarioScript("W1");
        Parallel.For(0, 4, w =>
        {
            var store = s.Store("W1");
            for (var i = 0; i < 10; i++)
            {
                store.Report(Reports.Make(agent: $"Agent{w}", kind: "progress", message: i.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            }
        });

        for (var w = 0; w < 4; w++)
        {
            var mine = s.Store("main").History(new HistoryFilter { Agent = $"Agent{w}" }).Rows.Select(r => (string)r["message"]!);
            Assert.Equal(Enumerable.Range(0, 10).Select(i => i.ToString(System.Globalization.CultureInfo.InvariantCulture)), mine);
        }
    }
}
