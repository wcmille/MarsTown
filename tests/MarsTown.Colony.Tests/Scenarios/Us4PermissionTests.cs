using System.Text.Json.Nodes;
using MarsTown.Colony.Permissions;
using MarsTown.Colony.Tests.Harness;

namespace MarsTown.Colony.Tests.Scenarios;

/// <summary>US4 sc.1-4 and SC-003: actions under the permission table (research R8, FR-012, FR-013).</summary>
public sealed class Us4PermissionTests
{
    private const string Base = "us4-draft-spec";
    private const string DraftSpec = "# Feature Specification: A\r\n\r\n**Status**: Draft\r\n\r\nBody.\r\n";

    /// <summary>What the tests look at after the script: the act results, the spec file, the store and the colony.</summary>
    private sealed record Outcome(IReadOnlyList<ActionResult> Acts, string Spec, IReadOnlyList<JsonObject> Reports, Model.ColonyModel Colony);

    private static Outcome Play(params string[] steps)
    {
        var scenario = ScenarioRunner.Load(Base);
        foreach (var step in steps)
        {
            scenario["script"]!.AsArray().Add(JsonNode.Parse(step));
        }

        Outcome? outcome = null;
        var result = ScenarioRunner.Check(Base, scenario, context =>
        {
            outcome = new Outcome(
                [.. context.Acts],
                File.ReadAllText(Path.Combine(context.Folder, "specs", "001-a", "spec.md")),
                context.Store.Reports,
                ColonyOpener.Open(context.Folder, context.Reader));
            return "{}";
        });
        Assert.True(result.Passed, result.Message);
        return outcome!;
    }

    private static string Act(string action, string actor, string? feature = "001-a") =>
        new JsonObject { ["step"] = "act", ["action"] = action, ["actor"] = actor, ["feature"] = feature }.ToJsonString();

    [Theory]
    [InlineData("agent")]
    [InlineData("watney")]
    public void Marking_a_spec_Planned_is_refused_for_anyone_but_the_commander(string actor)
    {
        var outcome = Play(Act("mark-planned", actor));

        var refusal = Assert.Single(outcome.Acts);
        Assert.Equal(ActionResult.Refused, refusal.Status);
        Assert.Equal("Watney", refusal.By);
        Assert.Equal("mark-planned", refusal.Action);
        Assert.Equal(actor, refusal.Actor);
        Assert.Equal("only the commander may mark a spec Planned", refusal.Reason);
        Assert.Equal(DraftSpec, outcome.Spec);
        Assert.Equal("Draft", Assert.Single(outcome.Colony.Features).Status);
        var decision = Assert.Single(outcome.Reports);
        JsonAssertions.Equal(
            $$"""{"template_version":1,"actor":"watney","agent":"Watney","kind":"decision","feature":"001-a","detail":{"refused":true,"action":"mark-planned","actor":"{{actor}}","reason":"only the commander may mark a spec Planned"},"recorded_at":"2026-12-16T10:00:00.000Z"}""",
            decision);
    }

    [Fact]
    public void The_refusal_answer_names_Watney_the_action_the_actor_and_the_reason()
    {
        var refusal = Play(Act("mark-planned", "agent")).Acts[0];

        JsonAssertions.Equal(
            """{"status":"refused","by":"Watney","action":"mark-planned","actor":"agent","reason":"only the commander may mark a spec Planned"}""",
            refusal.ToJson());
    }

    [Fact]
    public void The_commander_marks_a_spec_Planned_and_the_decision_is_recorded()
    {
        var outcome = Play(Act("mark-planned", "commander"));

        JsonAssertions.Equal("""{"status":"done","action":"mark-planned","feature":"001-a"}""", Assert.Single(outcome.Acts).ToJson());
        Assert.Equal("# Feature Specification: A\r\n\r\n**Status**: Planned (2026-12-16)\r\n\r\nBody.\r\n", outcome.Spec);
        Assert.Equal("Planned", Assert.Single(outcome.Colony.Features).Status);
        var stored = Assert.Single(outcome.Reports);
        JsonAssertions.Equal(
            """{"template_version":1,"actor":"commander","agent":"Commander","kind":"spec_status","feature":"001-a","detail":{"status":"Planned","changed_by":"commander","changed_at":"2026-12-16T10:00:00.000Z"},"recorded_at":"2026-12-16T10:00:00.000Z"}""",
            stored);
    }

    [Fact]
    public void A_feature_named_by_number_is_found()
    {
        var outcome = Play(Act("mark-planned", "commander", "1"));

        Assert.Equal("001-a", outcome.Acts[0].Feature);
        Assert.Contains("**Status**: Planned (2026-12-16)", outcome.Spec);
    }

    [Theory]
    [InlineData("agent")]
    [InlineData("watney")]
    public void An_edit_of_the_status_line_through_the_game_by_a_non_commander_is_refused_and_the_file_is_unchanged(string actor)
    {
        using var fixture = new ColonyFixture(git: true);
        fixture.WriteFile("specs/001-a/spec.md", DraftSpec);

        var edit = SpecStatusEditor.SetStatus(fixture.Folder, "001-a", Actors.Parse(actor)!.Value, "Planned (2026-12-16)");

        Assert.True(edit.Refused);
        Assert.Equal("only the commander may edit a spec's status line", edit.RefusedReason);
        Assert.Equal(DraftSpec, File.ReadAllText(Path.Combine(fixture.Folder, "specs", "001-a", "spec.md")));
    }

    [Theory]
    [InlineData("start-new-day", "feature 8")]
    [InlineData("approve-merge", "feature 6")]
    [InlineData("demolish-house", "feature 11")]
    public void Developer_only_actions_owned_by_later_features_are_unavailable_to_the_commander_and_refused_to_others(string action, string owner)
    {
        var outcome = Play(Act(action, "commander", null), Act(action, "agent", null), Act(action, "watney", null));

        JsonAssertions.Equal($$"""{"status":"unavailable","action":"{{action}}","message":"defined by {{owner}}"}""", outcome.Acts[0].ToJson());
        Assert.Equal([ActionResult.Refused, ActionResult.Refused], outcome.Acts.Skip(1).Select(a => a.Status));
        Assert.Equal(2, outcome.Reports.Count);
        Assert.All(outcome.Reports, r => Assert.Equal("decision", r["kind"]!.GetValue<string>()));
        Assert.Equal(DraftSpec, outcome.Spec);
    }

    [Theory]
    [InlineData("commit", "agent")]
    [InlineData("mark-planned", "developer")]
    public void An_unknown_action_or_actor_is_an_input_error_listing_the_known_ones(string action, string actor)
    {
        using var fixture = new ColonyFixture(git: true);
        fixture.WriteFile("specs/001-a/spec.md", DraftSpec);
        var store = new FakeStore(new Store.Tests.Harness.TestClock());
        var service = new ActionService(PermissionTable.Default, fixture.Folder, store, store, new Store.Tests.Harness.TestClock());

        var error = Assert.Throws<ActionInputException>(() => service.Act(new ActionRequest(action, actor, "001-a")));

        Assert.Contains(
            action == "commit"
                ? "known actions: mark-planned, start-new-day, approve-merge, demolish-house, say, sync-status"
                : "known actors: commander, watney, agent",
            error.Message);
    }

    [Theory]
    [InlineData("Planned\nInjected line")]
    [InlineData("Planned\rInjected line")]
    [InlineData("Planned\r\nInjected line")]
    public void Setting_a_status_containing_a_newline_is_rejected_and_leaves_the_file_unchanged(string statusText)
    {
        using var fixture = new ColonyFixture(git: true);
        fixture.WriteFile("specs/001-a/spec.md", DraftSpec);

        Assert.Throws<ActionInputException>(() =>
            SpecStatusEditor.SetStatus(fixture.Folder, "001-a", Actor.Commander, statusText));

        Assert.Equal(DraftSpec, File.ReadAllText(Path.Combine(fixture.Folder, "specs", "001-a", "spec.md")));
    }
}
