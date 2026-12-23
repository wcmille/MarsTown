using System.Text.Json.Nodes;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Game.Tests.Floyd;

/// <summary>
/// A refresh that finds no new event in the store reads again only what the clock can change (perf D1): the store's
/// history and the reads the clock cannot move are kept from the last refresh, counted by the store.
/// </summary>
public sealed class FolderSourceRefreshTests : IDisposable
{
    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();

    public FolderSourceRefreshTests() => Directory.CreateDirectory(Path.Combine(repo.MainPath, "specs"));

    public void Dispose() => repo.Dispose();

    private void Narrations(ColonyStore store, int count)
    {
        for (var i = 1; i <= count; i++)
        {
            var report = new JsonObject { ["template_version"] = 1, ["actor"] = "watney", ["agent"] = "Watney", ["kind"] = "narration", ["message"] = $"m{i}" };
            Assert.IsType<ReportStored>(store.Report(report.ToJsonString()));
        }
    }

    [Fact]
    public void A_refresh_with_no_new_event_keeps_the_history_it_read()
    {
        var store = new ColonyStore(RepositoryLocator.Locate(repo.MainPath), clock);
        Narrations(store, 20);
        clock.Advance(TimeSpan.FromHours(2));
        var source = new FolderSource(repo.MainPath, clock, main: null);
        var first = source.Colony();
        var firstRows = source.StoreRowsRead;

        var second = source.Colony();
        var secondRows = source.StoreRowsRead - firstRows;

        Assert.Equal(first, second);
        Assert.Same(first.Events, second.Events);
        Assert.Equal(1, secondRows); // only the desk's store state, which reads Watney's latest event; 42 before (perf D1)
    }
}
