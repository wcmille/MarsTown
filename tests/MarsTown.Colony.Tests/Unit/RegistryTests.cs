using System.Text.Json.Nodes;
using MarsTown.Colony.Registry;
using MarsTown.Colony.Tests.Harness;

namespace MarsTown.Colony.Tests.Unit;

/// <summary>T050 (template-v2 section 9 item 6, research R6): the place registry's ten names (014 D11 removed architecture-place).</summary>
public sealed class RegistryTests
{
    [Fact]
    public void The_place_registry_has_ten_stable_names()
    {
        Assert.Equal(
            ["construction-site", "colony-center", "farm", "alien-attack-site", "research-facility", "trash-area", "house", "data-core",
             "audit-office", "review-office"],
            PlaceTypes.All);
        Assert.Equal("audit-office", PlaceTypes.AuditOffice);
        Assert.Equal("review-office", PlaceTypes.ReviewOffice);
    }

    [Fact]
    public void An_office_workplace_resolves_without_a_warning_and_the_office_is_listed_only_when_an_agent_is_there()
    {
        var scenario = new JsonObject
        {
            ["fixture"] = new JsonObject
            {
                ["files"] = new JsonObject
                {
                    ["specs/README.md"] = "# Specs\n",
                    [".claude/agents/scrooge.md"] = "---\nname: scrooge\n---\n\nWorkplace: audit office\n",
                    [".claude/agents/xavier.md"] = "---\nname: xavier\n---\n\nWorkplace: review office\n",
                },
            },
            ["script"] = new JsonArray(JsonNode.Parse("""{"step":"report","report":{"actor":"agent","agent":"Scrooge","kind":"progress"}}""")),
            ["expected"] = JsonNode.Parse("""
                {"places":[{"id":"audit-office","type":"audit-office"},{"id":"colony-center","type":"colony-center"},{"id":"data-core","type":"data-core"},
                           {"id":"house:scrooge","type":"house"},{"id":"house:xavier","type":"house"}],
                 "warnings":[]}
                """),
        };

        var result = ScenarioRunner.Check("offices", scenario, ScenarioRunner.DeriveParts("places", "warnings"));

        Assert.True(result.Passed, result.Message);
    }
}
