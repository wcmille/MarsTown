using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Floyd;

/// <summary>A history read with a limit reads only the latest matching events, oldest first (perf D5, G9).</summary>
public sealed class HistoryLimitTests
{
    [Fact]
    public void A_limit_returns_only_the_latest_matching_events_oldest_first()
    {
        using var store = new TempStore();
        for (var i = 1; i <= 5; i++)
        {
            store.Report(Reports.Make(kind: "narration", message: $"m{i}"));
            store.Report(Reports.Make(agent: "Floyd", kind: "narration", message: $"f{i}"));
        }

        var rows = store.Store().History(new HistoryFilter { Agent = "Hodor", Limit = 2 }).Rows;

        Assert.Equal(["m4", "m5"], rows.Select(r => r["message"]!.GetValue<string>()));
    }
}
