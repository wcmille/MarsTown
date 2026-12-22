using System.Text.Json.Nodes;
using MarsTown.Colony.Sources;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Colony.Tests.Floyd;

/// <summary>
/// What one store snapshot costs, counted by the store (perf B5): queries do not grow with the number of items, each
/// view is read once, and the snapshot holds one connection.
/// </summary>
public sealed class StoreSnapshotCostTests : IDisposable
{
    private readonly TempStore temp = new();

    public StoreSnapshotCostTests() => temp.Store().EnsureDatabase();

    public void Dispose() => temp.Dispose();

    private static string Feature(int i) => $"{i:000}-feature";

    private static JsonObject SyncedStatus(int i) => new()
    {
        ["template_version"] = 1,
        ["actor"] = "watney",
        ["agent"] = StatusSync.AgentName,
        ["kind"] = "spec_status",
        ["feature"] = Feature(i),
        ["detail"] = new JsonObject { ["status"] = "Planned", ["from"] = "Draft" },
    };

    private static JsonObject Progress(int i) => new()
    {
        ["template_version"] = 1,
        ["actor"] = "agent",
        ["agent"] = $"Hodor{i}",
        ["kind"] = "progress",
        ["feature"] = Feature(i),
        ["message"] = $"on {i}",
    };

    private int seeded;

    /// <summary>A synced status and a live progress report for each feature up to <paramref name="count"/>, in one transaction.</summary>
    private void Seed(int count)
    {
        using var db = temp.OpenDatabase();
        DirectSql.Execute(db, "BEGIN;");
        for (var i = seeded + 1; i <= count; i++)
        {
            DirectSql.Insert(db, temp.WorktreePath, "b1", SyncedStatus(i).ToJsonString());
            DirectSql.Insert(db, temp.WorktreePath, "b1", Progress(i).ToJsonString());
        }

        DirectSql.Execute(db, "COMMIT;");
        seeded = count;
    }

    private int ConnectionsFor(int count, Func<StoreReader, int> read)
    {
        Seed(count);
        var store = temp.Store();
        Assert.Equal(count, read(new StoreReader(store)));
        return store.ReadConnections;
    }

    [Fact]
    public void Synced_spec_statuses_read_their_from_status_in_one_query_for_the_set()
    {
        var two = ConnectionsFor(2, r => r.SpecStatuses().Count(s => s.From == "Draft"));

        Assert.Equal(two, ConnectionsFor(20, r => r.SpecStatuses().Count(s => s.From == "Draft")));
    }

    [Fact]
    public void Live_progress_reads_the_events_of_all_features_in_one_query()
    {
        var two = ConnectionsFor(2, r => r.LiveProgress().Count);

        Assert.Equal(two, ConnectionsFor(20, r => r.LiveProgress().Count));
    }

    /// <summary>Rows each view gives when read once, each on a store of its own.</summary>
    private long RowsOfEachViewOnce()
    {
        long Rows(Func<ColonyStore, QueryResult> query)
        {
            var store = temp.Store();
            query(store);
            return store.RowsRead;
        }

        var history = temp.Store().History(new HistoryFilter()).Rows;
        return Rows(s => s.AgentsNow()) + Rows(s => s.InWorktree(null)) + Rows(s => s.OnFeature(null)) + Rows(s => s.SpecStatus(null))
            + Rows(s => s.SubjectState())
            + Rows(s => s.History(new HistoryFilter { Agent = "Watney", Actor = "watney", Kind = "narration", Limit = StoreReader.MessageLimit }))
            + history.Count(r => r["kind"]?.GetValue<string>() == "progress") // live progress events, read by id
            + history.Count(r => r["agent"]?.GetValue<string>() == StatusSync.AgentName); // synced statuses' events, read by id
    }

    [Fact]
    public void A_snapshot_reads_each_view_once()
    {
        Seed(3);
        var expected = RowsOfEachViewOnce();
        var store = temp.Store();

        var snapshot = StoreSnapshot.Read(new StoreReader(store));

        Assert.Equal(StoreState.Available, snapshot.State);
        Assert.Equal(3, snapshot.LatestPerAgent.Count(e => e.Live));
        Assert.Equal(expected, store.RowsRead);
    }

    [Fact]
    public void A_snapshot_reads_the_store_on_one_connection()
    {
        Seed(3);
        var store = temp.Store();

        var snapshot = StoreSnapshot.Read(new StoreReader(store));

        Assert.Equal(3, snapshot.LiveProgress.Count);
        Assert.Equal(3, snapshot.SpecStatuses.Count(s => s.From == "Draft"));
        Assert.Equal(1, store.ReadConnections);
    }

    [Fact]
    public void A_snapshot_with_no_new_event_reads_again_only_what_the_clock_changes()
    {
        Seed(3);
        temp.Report(new JsonObject { ["template_version"] = 1, ["actor"] = "watney", ["agent"] = "Watney", ["kind"] = "narration", ["message"] = "hello" }.ToJsonString());
        var timed = temp.Store();
        _ = timed.InWorktree(null);
        _ = timed.OnFeature(null);
        var expected = timed.RowsRead + 3; // the live views, then the 3 live progress events by id
        var store = temp.Store();
        var reader = new StoreReader(store);
        var first = StoreSnapshot.Read(reader);
        var before = store.RowsRead;

        var second = StoreSnapshot.Read(reader);

        Assert.Equal(expected, store.RowsRead - before);
        Assert.Equal(first.SpecStatuses, second.SpecStatuses);
        Assert.Equal(first.SubjectStates, second.SubjectStates);
        Assert.Equal(first.Messages.Select(m => m.Message), second.Messages.Select(m => m.Message));
        Assert.Equal(first.LatestPerAgent.Select(e => (e.Agent, e.Kind, e.Live)), second.LatestPerAgent.Select(e => (e.Agent, e.Kind, e.Live)));

        temp.Report(new JsonObject { ["template_version"] = 1, ["actor"] = "watney", ["agent"] = "Watney", ["kind"] = "narration", ["message"] = "again" }.ToJsonString());
        Assert.Equal(["hello", "again"], StoreSnapshot.Read(reader).Messages.Select(m => m.Message));
    }
}
