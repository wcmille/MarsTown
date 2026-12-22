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
}
