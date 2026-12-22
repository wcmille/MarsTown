using MarsTown.Presence;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>017 T002: the file and the instance id a report carries in <c>detail</c> (data-model StoredReport).</summary>
public sealed class AnonymousReportFieldsTests
{
    private static StoredReport ReadBack(string? detailJson, string kind = "progress")
    {
        using var script = new ScenarioScript("W1");
        var result = script.Report("W1", Reports.Make(agent: "general-purpose", kind: kind, version: 2, detailJson: detailJson));
        Assert.True((string?)result["status"] == "stored", result.ToJsonString());
        return Assert.Single(StoredReport.ReadAll(script.Store("W1"), new HistoryFilter()));
    }

    [Fact]
    public void A_string_file_and_a_safe_agent_id_are_read()
    {
        var report = ReadBack("""{"file":"src/A.cs","agent_id":"a1_B-2"}""");
        Assert.Equal("src/A.cs", report.File);
        Assert.Equal("a1_B-2", report.InstanceId);
    }

    [Theory]
    [InlineData("""{"file":42,"agent_id":7}""")]
    [InlineData("""{"file":null,"agent_id":""}""")]
    [InlineData("""{"file":["a"],"agent_id":"has space"}""")]
    [InlineData("""{"file":{"p":"a"},"agent_id":"../x"}""")]
    [InlineData("""{"other":"src/A.cs","id":"abc"}""")]
    [InlineData(null)]
    public void Anything_else_gives_no_file_and_no_instance_id(string? detailJson)
    {
        var report = ReadBack(detailJson);
        Assert.Null(report.File);
        Assert.Null(report.InstanceId);
    }

    [Fact]
    public void An_agent_id_longer_than_64_characters_is_not_an_instance_id()
    {
        Assert.Null(ReadBack($$"""{"agent_id":"{{new string('a', 65)}}"}""").InstanceId);
        Assert.Equal(new string('a', 64), ReadBack($$"""{"agent_id":"{{new string('a', 64)}}"}""").InstanceId);
    }

    [Fact]
    public void A_named_report_without_detail_reads_as_before()
    {
        var report = ReadBack(null, kind: "started");
        Assert.Equal("general-purpose", report.Agent);
        Assert.Equal("started", report.Kind);
        Assert.False(report.IsTypedRequest);
    }
}
