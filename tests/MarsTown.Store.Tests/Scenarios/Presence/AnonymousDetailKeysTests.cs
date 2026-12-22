using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>
/// Pin (017 T001, research R5): <c>detail.file</c> and <c>detail.agent_id</c> are free keys of <c>started</c> and
/// <c>progress</c> at template versions 1 and 2, so feature 017 needs no template change (FR-014).
/// </summary>
public sealed class AnonymousDetailKeysTests
{
    [Theory]
    [InlineData("started", 1)]
    [InlineData("started", 2)]
    [InlineData("progress", 1)]
    [InlineData("progress", 2)]
    public void A_report_with_a_file_and_an_agent_id_is_stored_and_read_back_with_both_keys(string kind, int version)
    {
        using var script = new ScenarioScript("W1");
        var result = script.Report(
            "W1",
            Reports.Make(agent: "general-purpose", kind: kind, version: version, detailJson: """{"file":"src/MarsTown.Scene/TextFit.cs","agent_id":"a1b2-c3"}"""));
        Assert.True((string?)result["status"] == "stored", result.ToJsonString());

        var detail = Assert.Single(script.History()["rows"]!.AsArray())!["detail"]!;
        Assert.Equal("src/MarsTown.Scene/TextFit.cs", (string?)detail["file"]);
        Assert.Equal("a1b2-c3", (string?)detail["agent_id"]);
    }
}
