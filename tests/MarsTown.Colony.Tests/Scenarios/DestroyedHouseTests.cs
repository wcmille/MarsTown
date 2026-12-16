using System.Text.Json.Nodes;
using MarsTown.Colony.Tests.Harness;

namespace MarsTown.Colony.Tests.Scenarios;

/// <summary>T048 (research R18; data-model.md <c>Place.locked</c>, <c>Agent.house</c>): destroyed houses and the locked facility.</summary>
public sealed class DestroyedHouseTests
{
    private static string State(string state, string subject, string? agent = null, int version = 2)
    {
        var detail = new JsonObject { ["state"] = state, ["subject"] = subject };
        if (agent is not null)
        {
            detail["agent"] = agent;
        }

        detail["action"] = $"{(state == "built" ? "build" : "demolish")}-{subject}";
        detail["result"] = "done";
        return new JsonObject
        {
            ["step"] = "report",
            ["report"] = new JsonObject { ["template_version"] = version, ["actor"] = "commander", ["agent"] = "Commander", ["kind"] = "decision", ["detail"] = detail },
        }.ToJsonString();
    }

    private static JsonObject Play(bool real, params string[] steps)
    {
        var scenario = ScenarioRunner.Load("us2-wright");
        scenario["fixture"]!["files"]![".claude/agents/hodor.md"] = new JsonArray("---", "name: hodor", "---", "", "Workplace: construction site");
        if (real)
        {
            scenario["fixture"]!["store"] = "real";
        }

        foreach (var step in steps)
        {
            scenario["script"]!.AsArray().Add(JsonNode.Parse(step));
        }

        scenario["expected"] = new JsonObject();
        JsonObject? colony = null;
        var result = ScenarioRunner.Check("destroyed houses", scenario, context =>
        {
            colony = JsonNode.Parse(ScenarioRunner.DeriveColony(context))!.AsObject();
            Assert.True(File.Exists(Path.Combine(context.Folder, ".claude", "agents", "hodor.md")));
            return "{}";
        });
        Assert.True(result.Passed, result.Message);
        return colony!;
    }

    private static JsonObject Agent(JsonObject colony, string name) =>
        colony["agents"]!.AsArray().Single(a => a!["name"]!.GetValue<string>() == name)!.AsObject();

    private static IEnumerable<string> Ids(JsonObject colony, string list) =>
        colony[list]!.AsArray().Select(o => o!["id"]!.GetValue<string>());

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_destroyed_house_is_hidden_and_the_agent_stays_listed(bool real)
    {
        var colony = Play(real, State("destroyed", "house", "Hodor"));

        var hodor = Agent(colony, "Hodor");
        Assert.Null(hodor["house"]);
        Assert.Null(hodor["place"]);
        Assert.DoesNotContain("house:hodor", Ids(colony, "objects"));
        Assert.DoesNotContain("house:hodor", Ids(colony, "places"));
        Assert.Equal("house:wright", Agent(colony, "Wright")["house"]!.GetValue<string>());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_later_built_event_restores_the_house(bool real)
    {
        var colony = Play(real, State("destroyed", "house", "Hodor"), State("built", "house", "Hodor"));

        Assert.Equal("house:hodor", Agent(colony, "Hodor")["house"]!.GetValue<string>());
        Assert.Contains("house:hodor", Ids(colony, "objects"));
    }

    [Theory]
    [InlineData(false, "destroyed", true)]
    [InlineData(false, "built", false)]
    [InlineData(true, "destroyed", true)]
    public void The_facility_place_is_locked_while_its_latest_state_is_destroyed(bool real, string state, bool locked)
    {
        var colony = Play(real, State(state, "facility"));

        var facility = colony["places"]!.AsArray().Single(p => p!["id"]!.GetValue<string>() == "research-facility")!;
        Assert.Equal(locked, facility["locked"]!.GetValue<bool>());
        Assert.Equal(["id", "type", "locked"], facility.AsObject().Select(p => p.Key));
    }

    [Fact]
    public void In_the_real_store_a_template_version_1_decision_is_not_a_state_event()
    {
        var colony = Play(true, State("destroyed", "house", "Hodor", version: 1));

        Assert.Equal("house:hodor", Agent(colony, "Hodor")["house"]!.GetValue<string>());
    }

    [Fact]
    public void Without_a_facility_state_no_facility_place_is_listed() =>
        Assert.DoesNotContain("research-facility", Ids(Play(false), "places"));
}
