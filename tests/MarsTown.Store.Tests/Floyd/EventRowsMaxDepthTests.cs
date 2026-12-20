using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Floyd;

public sealed class EventRowsMaxDepthTests
{
    [Fact]
    public void Query_reads_accepted_report_with_detail_nested_deeper_than_64()
    {
        // Depth 80 is well below ReportValidator's limit (1000) but exceeds JsonNode.Parse's default (64).
        const int depth = 80;
        var nested = new string('[', depth) + "1" + new string(']', depth);
        var report = "{\"template_version\":1,\"actor\":\"agent\",\"agent\":\"Hodor\",\"kind\":\"started\",\"feature\":\"002-colony-store\",\"message\":\"deep\",\"detail\":{\"nested\":" + nested + "}}";

        using var s = new ScenarioScript("W1");
        var reportResult = s.Report("W1", report);
        Assert.Equal("stored", reportResult["status"]?.GetValue<string>());

        var result = s.Query("W1", q => q.History(new HistoryFilter()));

        Assert.Single(result["rows"]!.AsArray());
    }
}
