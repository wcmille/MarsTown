using System.Text.Json.Nodes;
using MarsTown.Colony.Registry;
using MarsTown.Colony.Tests.Harness;

namespace MarsTown.Colony.Tests.Scenarios;

/// <summary>T040 (research R14): reserved names are never agents.</summary>
public sealed class ReservedNamesTests
{
    [Fact]
    public void Reports_from_reserved_names_give_no_agent_house_or_warning_and_an_unknown_agent_still_warns()
    {
        var scenario = ScenarioRunner.Load("us2-wright");
        foreach (var name in new[] { "Commander", "watney", "STATUSSYNC", "MarsTown", "Ghost" })
        {
            scenario["script"]!.AsArray().Add(new JsonObject
            {
                ["step"] = "report",
                ["report"] = new JsonObject { ["actor"] = "agent", ["agent"] = name, ["kind"] = "progress" },
            });
        }

        scenario["expected"] = JsonNode.Parse("""
            {"agents":[
              {"name":"Ghost","known":false,"house":null,"workplace_types":[],"place":null,
               "last_report":{"kind":"progress","feature":null,"place_type":null,"recorded_at":"2026-12-16T10:00:00.000Z","live":true}},
              {"name":"Wright","known":true,"house":"house:wright","workplace_types":["farm","architecture-place"],"place":"architecture-place",
               "last_report":{"kind":"progress","feature":null,"place_type":"architecture-place","recorded_at":"2026-12-16T10:00:00.000Z","live":true}}],
             "warnings":[{"code":"agent-unknown","subject":"Ghost","message":"reports from an agent with no definition file; no house and no place"}]}
            """);

        var result = ScenarioRunner.Check("reserved names", scenario, ScenarioRunner.DeriveParts("agents", "warnings"));

        Assert.True(result.Passed, result.Message);
    }

    [Theory]
    [InlineData("commander", true)]
    [InlineData("Watney", true)]
    [InlineData("statussync", true)]
    [InlineData("MARSTOWN", true)]
    [InlineData("Hodor", false)]
    public void Reserved_names_match_case_insensitively(string name, bool reserved) =>
        Assert.Equal(reserved, ReservedNames.IsReserved(name));
}
