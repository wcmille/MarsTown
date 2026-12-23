using System.Text.Json.Nodes;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Game.Tests;

/// <summary>A folder's history can be read as only its latest events, for the ticker and the sound code (perf G9).</summary>
public sealed class FolderHistoryLimitTests : IDisposable
{
    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();

    public void Dispose() => repo.Dispose();

    [Fact]
    public void A_limited_history_holds_only_the_latest_events_oldest_first()
    {
        var store = new ColonyStore(RepositoryLocator.Locate(repo.MainPath), clock);
        for (var i = 1; i <= 5; i++)
        {
            var report = new JsonObject { ["template_version"] = 1, ["actor"] = "agent", ["agent"] = "Hodor", ["kind"] = "narration", ["message"] = $"m{i}" };
            Assert.IsType<ReportStored>(store.Report(report.ToJsonString()));
        }

        var source = new FolderSource(repo.MainPath, clock, main: null);

        var rows = JsonNode.Parse(source.HistoryJson(2))!.AsArray();
        Assert.Equal(["m4", "m5"], rows.Select(r => r!["message"]!.GetValue<string>()));
        Assert.Equal(5, JsonNode.Parse(source.HistoryJson(limit: null))!.AsArray().Count);
    }
}
