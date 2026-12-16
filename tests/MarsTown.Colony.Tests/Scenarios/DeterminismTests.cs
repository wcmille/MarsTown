using MarsTown.Colony.Tests.Harness;

namespace MarsTown.Colony.Tests.Scenarios;

/// <summary>T033, SC-004: deriving the same project twice gives byte-identical JSON.</summary>
public sealed class DeterminismTests
{
    [Fact]
    public void Deriving_twice_and_after_unrelated_changes_gives_byte_identical_json()
    {
        var outputs = new List<string>();
        var scenario = ScenarioRunner.Load("us2-places");
        scenario["expected"] = new System.Text.Json.Nodes.JsonObject();
        var result = ScenarioRunner.Check("us2-places (determinism)", scenario, context =>
        {
            outputs.Add(ScenarioRunner.DeriveColony(context));
            outputs.Add(ScenarioRunner.DeriveColony(context));
            context.Fixture.WriteFile("README.md", "unrelated\n");
            context.Fixture.WriteFile("docs/notes.md", "unrelated\n");
            context.Fixture.Commit("unrelated change");
            outputs.Add(ScenarioRunner.DeriveColony(context));
            return "{}";
        });

        Assert.True(result.Passed, result.Message);
        Assert.Equal(outputs[0], outputs[1]);
        Assert.Equal(outputs[0], outputs[2]);
    }
}
