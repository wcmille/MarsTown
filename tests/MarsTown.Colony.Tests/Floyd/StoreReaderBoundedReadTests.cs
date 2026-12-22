using System.Text.Json.Nodes;
using MarsTown.Colony.Sources;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Colony.Tests.Floyd;

/// <summary>The store reader reads only the history rows it uses, counted by the store (perf D5, D15).</summary>
public sealed class StoreReaderBoundedReadTests : IDisposable
{
    private readonly TempStore temp = new();

    public StoreReaderBoundedReadTests() => temp.Store().EnsureDatabase();

    public void Dispose() => temp.Dispose();

    /// <summary>Writes the reports in one transaction, straight into the events table, to keep the test fast.</summary>
    private void Insert(IEnumerable<JsonObject> reports)
    {
        using var db = temp.OpenDatabase();
        DirectSql.Execute(db, "BEGIN;");
        foreach (var report in reports)
        {
            DirectSql.Insert(db, temp.WorktreePath, "b1", report.ToJsonString());
        }

        DirectSql.Execute(db, "COMMIT;");
    }

    private static JsonObject Report(string actor, string agent, string kind, string? message = null) => new()
    {
        ["template_version"] = 1,
        ["actor"] = actor,
        ["agent"] = agent,
        ["kind"] = kind,
        ["message"] = message,
    };

    [Fact]
    public void Watney_messages_read_only_the_latest_limit_of_his_narrations()
    {
        Insert([
            .. Enumerable.Range(1, StoreReader.MessageLimit + 10).Select(i => Report("watney", "Watney", "narration", $"w{i}")),
            Report("agent", "Watney", "narration", "not by Watney"),
            Report("watney", "Watney", "progress", "not a narration"),
        ]);
        var store = temp.Store();

        var messages = new StoreReader(store).WatneyMessages();

        Assert.Equal(StoreReader.MessageLimit, messages.Count);
        Assert.Equal("w11", messages[0].Message);
        Assert.Equal($"w{StoreReader.MessageLimit + 10}", messages[^1].Message);
        Assert.Equal(StoreReader.MessageLimit, store.RowsRead);
    }

    private static IEnumerable<JsonObject> FeatureChatter(int count) =>
        Enumerable.Range(1, count).Select(i => new JsonObject
        {
            ["template_version"] = 2,
            ["actor"] = "agent",
            ["agent"] = "Floyd",
            ["kind"] = "bug_found",
            ["feature"] = "002-colony-store",
            ["detail"] = new JsonObject { ["count"] = 1, ["bugs"] = new JsonArray(new JsonObject { ["id"] = $"B{i}", ["description"] = "a bug" }) },
        });

    [Fact]
    public void A_synced_spec_status_reads_only_its_own_event_for_the_from_status()
    {
        Insert([
            .. FeatureChatter(40),
            new JsonObject
            {
                ["template_version"] = 1,
                ["actor"] = "watney",
                ["agent"] = StatusSync.AgentName,
                ["kind"] = "spec_status",
                ["feature"] = "002-colony-store",
                ["detail"] = new JsonObject { ["status"] = "Planned", ["from"] = "Draft" },
            },
        ]);
        var store = temp.Store();

        var copy = Assert.Single(new StoreReader(store).SpecStatuses());

        Assert.Equal("Draft", copy.From);
        Assert.Equal(2, store.RowsRead); // the spec status row, then its event for detail.from
    }

    [Fact]
    public void Live_progress_reads_only_the_live_progress_events_of_the_feature()
    {
        Insert(FeatureChatter(40));
        var progress = Report("agent", "Hodor", "progress", "on it");
        progress["feature"] = "002-colony-store";
        temp.Report(progress.ToJsonString());
        var onFeature = temp.Store().OnFeature(null).Rows.Count;
        var store = temp.Store();

        var live = Assert.Single(new StoreReader(store).LiveProgress());

        Assert.Equal("on it", live.Message);
        Assert.Equal(onFeature + 1, store.RowsRead);
    }
}
