using MarsTown.Colony.Permissions;
using MarsTown.Colony.Tests.Harness;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Colony.Tests.Unit;

/// <summary>T044 (research R16): an optional gate asked before the permission table.</summary>
public sealed class ActionGateTests : IDisposable
{
    private readonly ColonyFixture fixture = new(git: true);
    private readonly TestClock clock = new();
    private readonly FakeStore store;

    public ActionGateTests()
    {
        store = new FakeStore(clock);
        fixture.WriteFile("specs/001-a/spec.md", "# Feature Specification: A\n\n**Status**: Draft\n");
    }

    public void Dispose() => fixture.Dispose();

    private sealed class Gate(string? reason) : IActionGate
    {
        public List<(string Action, Actor Actor, string? Feature)> Asked { get; } = [];

        public string? Check(string action, Actor actor, string? feature)
        {
            Asked.Add((action, actor, feature));
            return reason;
        }
    }

    private ActionService Service(IActionGate? gate) =>
        new(PermissionTable.Default, fixture.Folder, store, store, clock) { Gate = gate };

    [Fact]
    public void A_gate_is_asked_first_and_its_refusal_has_the_normal_shape_and_is_recorded()
    {
        var gate = new Gate("the colony is replaying the past");

        var result = Service(gate).Act(new ActionRequest("mark-planned", "commander", "001-a"));

        Assert.Equal([("mark-planned", Actor.Commander, (string?)"001-a")], gate.Asked);
        JsonAssertions.Equal(
            """{"status":"refused","by":"Watney","action":"mark-planned","actor":"commander","reason":"the colony is replaying the past"}""",
            result.ToJson());
        var decision = Assert.Single(store.Reports);
        Assert.Equal("decision", decision["kind"]!.GetValue<string>());
        Assert.Equal("the colony is replaying the past", decision["detail"]!["reason"]!.GetValue<string>());
        Assert.Contains("**Status**: Draft", File.ReadAllText(Path.Combine(fixture.Folder, "specs", "001-a", "spec.md")));
    }

    [Fact]
    public void Without_a_gate_the_table_decides_as_before()
    {
        var result = Service(null).Act(new ActionRequest("mark-planned", "commander", "001-a"));

        Assert.Equal(ActionResult.Done, result.Status);
    }

    [Fact]
    public void A_gate_cannot_allow_what_the_table_refuses()
    {
        var result = Service(new Gate(null)).Act(new ActionRequest("mark-planned", "agent", "001-a"));

        Assert.Equal(ActionResult.Refused, result.Status);
        Assert.Equal("only the commander may mark a spec Planned", result.Reason);
    }
}
