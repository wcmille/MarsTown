using System.Text.Json.Nodes;
using MarsTown.Colony.Tests.Harness;

namespace MarsTown.Colony.Tests.Scenarios;

/// <summary>US2: places and where each agent is (research R6, FR-005, FR-006), on the in-memory store.</summary>
public sealed class Us2PlacesTests
{
    [Fact]
    public void Each_agent_is_at_the_place_its_live_report_names_or_at_its_house() =>
        ScenarioRunner.Run("us2-places", ScenarioRunner.DeriveParts("agents", "places", "objects", "warnings"));

    [Fact]
    public void Wright_goes_to_the_architecture_place_when_his_report_names_it() =>
        ScenarioRunner.Run("us2-wright", ScenarioRunner.DeriveParts("agents", "warnings"));

    [Fact]
    public void A_report_naming_a_type_not_in_the_agents_list_is_reported_and_the_agent_stays_home()
    {
        var scenario = ScenarioRunner.Load("us2-wright");
        scenario["script"]!.AsArray().Add(JsonNode.Parse(
            """{"step":"report","report":{"actor":"agent","agent":"Wright","kind":"progress","place_type":"research facility"}}"""));
        scenario["expected"] = JsonNode.Parse("""
            {"agents":[{"name":"Wright","known":true,"house":"house:wright","workplace_types":["farm","architecture-place"],"place":"house:wright",
              "last_report":{"kind":"progress","feature":null,"place_type":"research facility","recorded_at":"2026-12-16T10:00:00.000Z","live":true}}],
             "warnings":[{"code":"place-type-not-listed","subject":"Wright","message":"report names place type 'research-facility', which is not in the agent's Workplace: list; the agent stays at its house"}]}
            """);

        var result = ScenarioRunner.Check("us2-wright (not listed)", scenario, ScenarioRunner.DeriveParts("agents", "warnings"));

        Assert.True(result.Passed, result.Message);
    }

    [Fact]
    public void An_expired_report_or_a_construction_site_without_a_spec_leaves_the_agent_home() =>
        ScenarioRunner.Run("us2-expiry-and-missing-feature", ScenarioRunner.DeriveParts("agents", "warnings"));
}
