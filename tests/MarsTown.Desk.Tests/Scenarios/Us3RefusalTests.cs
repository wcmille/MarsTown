using System.Text.Json.Nodes;
using MarsTown.Colony;
using MarsTown.Colony.Permissions;
using MarsTown.Desk.Tests.Harness;

namespace MarsTown.Desk.Tests.Scenarios;

/// <summary>T014, US3: agents and Watney cannot do developer-only actions (FR-005, FR-006, SC-003, research R5).</summary>
public sealed class Us3RefusalTests : IDisposable
{
    private readonly DeskFixture fixture = new();
    private readonly long question;
    private readonly long request;
    private readonly string spec;

    public Us3RefusalTests()
    {
        spec = fixture.WriteSpec("004-map", "Draft");
        question = fixture.Question("Hodor", "which of A or B?");
        request = fixture.MergeRequest("hodor/004-map");
    }

    public void Dispose() => fixture.Dispose();

    public static TheoryData<string, string> Attempts()
    {
        var data = new TheoryData<string, string>();
        foreach (var action in DeskPermissions.CommanderOnly)
        {
            data.Add(action, "Hodor");
            data.Add(action, "Watney");
        }

        data.Add(DeskPermissions.AskQuestion, "Watney");
        return data;
    }

    private static DeskActor ActorOf(string name) => name == "Watney" ? DeskActor.Watney : DeskActor.Agent(name);

    private DeskResult Attempt(string action, DeskActor actor, bool confirmed)
    {
        var desk = fixture.Actions();
        return action switch
        {
            DeskPermissions.MarkPlanned => desk.MarkPlanned(actor, "004-map", confirmed),
            DeskPermissions.BackToDraft => desk.BackToDraft(actor, "004-map", confirmed),
            DeskPermissions.AnswerQuestion => desk.AnswerQuestion(actor, question, "A"),
            DeskPermissions.ApproveMerge => desk.ApproveMerge(actor, request, null, confirmed),
            DeskPermissions.RejectMerge => desk.RejectMerge(actor, request, "not ready", confirmed),
            DeskPermissions.DeferMerge => desk.DeferMerge(actor, request, null, confirmed),
            _ => desk.AskQuestion(actor, "may I?"),
        };
    }

    [Theory]
    [MemberData(nameof(Attempts))]
    public void Every_developer_only_action_is_refused_as_Watney_declining_and_changes_nothing(string action, string who)
    {
        var colonyBefore = fixture.ColonyJson();
        var eventsBefore = fixture.Events().Count;
        var actor = ActorOf(who);

        var result = Attempt(action, actor, confirmed: true);

        Assert.Equal(DeskResult.Refused, result.Status);
        Assert.Equal("Watney", result.Source);
        Assert.Contains(action, result.Ticker, StringComparison.Ordinal);
        Assert.Contains(who, result.Ticker, StringComparison.Ordinal);
        Assert.Equal(spec, File.ReadAllText(fixture.SpecPath("004-map")));
        Assert.Equal(colonyBefore, fixture.ColonyJson());
        var stored = fixture.Events();
        Assert.Equal(eventsBefore + 1, stored.Count);
        var refusal = stored[^1];
        Assert.Equal("decision", (string)refusal["kind"]!);
        Assert.True((bool)refusal["detail"]!["refused"]!);
        Assert.Equal(action, (string)refusal["detail"]!["action"]!);
    }

    [Fact]
    public void Sc1_Hodor_attempting_Mark_Planned_is_named_in_Watneys_line()
    {
        var result = fixture.Actions().MarkPlanned(DeskActor.Agent("Hodor"), "004-map", confirmed: true);

        Assert.Equal(
            "Watney declined: Hodor may not mark-planned on 004-map; only the commander may mark a spec Planned",
            result.Ticker);
        Assert.Equal("only the commander may mark a spec Planned", result.Reason);
    }

    [Fact]
    public void Permission_is_checked_before_confirmation()
    {
        var result = fixture.Actions().MarkPlanned(DeskActor.Agent("Hodor"), "004-map", confirmed: false);

        Assert.Equal(DeskResult.Refused, result.Status);
    }

    [Fact]
    public void A_gate_refusal_is_a_refusal_too()
    {
        var desk = new DeskActions(fixture.Folder, fixture.Store, fixture.Table(), fixture.Clock) { Gate = new ClosedGate() };

        var result = desk.MarkPlanned(DeskActor.Commander, "004-map", confirmed: true);

        Assert.Equal(DeskResult.Refused, result.Status);
        Assert.Equal("time-lapse is playing", result.Reason);
        Assert.Equal(spec, File.ReadAllText(fixture.SpecPath("004-map")));
    }

    [Fact]
    public void Sc3_an_agent_editing_the_status_line_through_the_game_is_refused_by_the_003_guard()
    {
        var edit = SpecStatusEditor.SetStatus(fixture.Folder, "004-map", Actor.Agent, "Planned (2026-12-16)");

        Assert.True(edit.Refused);
        Assert.Equal(spec, File.ReadAllText(fixture.SpecPath("004-map")));
    }

    [Fact]
    public void Sc4_the_commander_is_the_only_actor_allowed_for_each_commander_only_row()
    {
        var table = fixture.Table();

        Assert.All(DeskPermissions.CommanderOnly, a => Assert.Equal([Actor.Commander], table.Find(a)!.Allowed));
    }

    private sealed class ClosedGate : IActionGate
    {
        public string? Check(string action, Actor actor, string? feature) => "time-lapse is playing";
    }
}
