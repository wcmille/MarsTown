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

    private void SyncedStatus(int i) => temp.Report(new JsonObject
    {
        ["template_version"] = 1,
        ["actor"] = "watney",
        ["agent"] = StatusSync.AgentName,
        ["kind"] = "spec_status",
        ["feature"] = Feature(i),
        ["detail"] = new JsonObject { ["status"] = "Planned", ["from"] = "Draft" },
    }.ToJsonString());

    private void Progress(int i) => temp.Report(new JsonObject
    {
        ["template_version"] = 1,
        ["actor"] = "agent",
        ["agent"] = $"Hodor{i}",
        ["kind"] = "progress",
        ["feature"] = Feature(i),
        ["message"] = $"on {i}",
    }.ToJsonString());

    private int ConnectionsFor(int count, Func<StoreReader, int> read)
    {
        for (var i = 1; i <= count; i++)
        {
            SyncedStatus(i);
            Progress(i);
        }

        var store = temp.Store();
        Assert.Equal(count, read(new StoreReader(store)));
        return store.ReadConnections;
    }

    [Fact]
    public void Synced_spec_statuses_read_their_from_status_in_one_query_for_the_set()
    {
        var two = ConnectionsFor(2, r => r.SpecStatuses().Count(s => s.From == "Draft"));
        using var more = new StoreSnapshotCostTests();

        Assert.Equal(two, more.ConnectionsFor(20, r => r.SpecStatuses().Count(s => s.From == "Draft")));
    }

    [Fact]
    public void Live_progress_reads_the_events_of_all_features_in_one_query()
    {
        var two = ConnectionsFor(2, r => r.LiveProgress().Count);
        using var more = new StoreSnapshotCostTests();

        Assert.Equal(two, more.ConnectionsFor(20, r => r.LiveProgress().Count));
    }
}
