using MarsTown.Presence;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>User Story 1 - Watch an agent arrive at its work. The walk from the house takes 10 seconds (FR-005).</summary>
public sealed class ArrivalScenarios
{
    private const string F004 = PresenceScenario.Feature004;

    [Fact]
    public void US1_1_Hodor_starting_feature_004_works_inside_its_building()
    {
        using var s = new PresenceScenario("W1") { Agents = new(FakeAgentDirectory.Hodor) };
        s.Report("W1", "Hodor", feature: F004, placeType: "construction-site");
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        s.Expect(
            """
            {"at":"2026-12-16T10:01:00.000Z","warnings":[],"rows":[
              {"agent":"Hodor","worktree_path":"{W1}","branch":"b1","state":"working","animation":"welding","place":"construction-site:004-map-ui-shell",
               "at_house":false,"inside_building":true,"walk":null,"since":"2026-12-16T10:00:10.000Z","live":true,"note":null,"label":"Hodor"}]}
            """,
            s.Snapshot());
    }

    [Fact]
    public void US1_1_with_one_workplace_type_the_report_may_leave_out_place_type()
    {
        using var s = new PresenceScenario("W1") { Agents = new(FakeAgentDirectory.Hodor) };
        s.Report("W1", "Hodor", feature: F004);
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        Assert.Equal("construction-site:004-map-ui-shell", (string?)s.Row("Hodor")["place"]);
    }

    [Fact]
    public void US1_2_Hodor_finishing_walks_home_from_the_building_then_sleeps_in_his_house()
    {
        using var s = new PresenceScenario("W1") { Agents = new(FakeAgentDirectory.Hodor) };
        s.Report("W1", "Hodor", feature: F004, placeType: "construction-site");
        s.Clock.Advance(TimeSpan.FromMinutes(5));
        s.Report("W1", "Hodor", kind: "done", feature: F004, placeType: "construction-site");
        s.Clock.Advance(TimeSpan.FromSeconds(4));

        s.Expect(
            """
            {"agent":"Hodor","worktree_path":"{W1}","branch":"b1","state":"walking","animation":"walking","place":null,"at_house":true,"inside_building":false,
             "walk":{"from":"construction-site:004-map-ui-shell","to":"house:Hodor","started_at":"2026-12-16T10:05:00.000Z","ends_at":"2026-12-16T10:05:10.000Z","reason":"done"},
             "since":"2026-12-16T10:05:00.000Z","live":false,"note":null,"label":"Hodor"}
            """,
            s.Row("Hodor"));

        s.Clock.Advance(TimeSpan.FromSeconds(6));
        Assert.Equal("sleeping", (string?)s.Row("Hodor")["state"]);
        Assert.True((bool)s.Row("Hodor")["at_house"]!);
        Assert.False((bool)s.Row("Hodor")["inside_building"]!);
    }

    [Fact]
    public void US1_2_a_done_report_without_a_place_walks_home_from_where_the_agent_was()
    {
        using var s = new PresenceScenario("W1") { Agents = new(FakeAgentDirectory.Hodor) };
        s.Report("W1", "Hodor", feature: F004);
        s.Clock.Advance(TimeSpan.FromMinutes(5));
        s.Report("W1", "Hodor", kind: "done");

        Assert.Equal("construction-site:004-map-ui-shell", (string?)s.Row("Hodor")["walk"]!["from"]);
    }

    [Fact]
    public void US1_3_Floyd_hunting_bugs_stays_by_his_house_with_a_note_while_his_place_is_not_on_the_map()
    {
        using var s = new PresenceScenario("W1") { Agents = new(FakeAgentDirectory.Floyd) };
        s.Report("W1", "Floyd", kind: "bug_found", placeType: "alien-attack-site");
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        s.Expect(
            """
            {"agent":"Floyd","worktree_path":"{W1}","branch":"b1","state":"working","animation":"welding","place":null,"at_house":true,"inside_building":false,
             "walk":null,"since":"2026-12-16T10:00:00.000Z","live":true,"note":"workplace type not on the map yet: alien-attack-site","label":"Floyd"}
            """,
            s.Row("Floyd"));
    }

    [Fact]
    public void US1_4_an_agent_whose_definition_names_an_unknown_type_is_shown_at_its_house_with_a_note()
    {
        var belle = new AgentDefinition("Belle", "house:Belle", ["moon-base"]);
        using var s = new PresenceScenario("W1") { Agents = new(belle) };
        s.Report("W1", "Belle", kind: "progress");

        var row = s.Row("Belle");
        Assert.Equal("working", (string?)row["state"]);
        Assert.Null((string?)row["place"]);
        Assert.True((bool)row["at_house"]!);
        Assert.Equal("workplace type not on the map yet: moon-base", (string?)row["note"]);
    }

    [Fact]
    public void US1_4_an_agent_with_no_Workplace_line_is_shown_at_its_house_with_a_note()
    {
        var carol = new AgentDefinition("Carol", "house:Carol", []);
        using var s = new PresenceScenario("W1") { Agents = new(carol) };
        s.Report("W1", "Carol", placeType: "trash-area");

        Assert.Equal("no Workplace line", (string?)s.Row("Carol")["note"]);
        Assert.True((bool)s.Row("Carol")["at_house"]!);
    }

    [Fact]
    public void US1_5_Hodor_with_an_open_question_waits_for_a_decision_inside_the_building()
    {
        using var s = new PresenceScenario("W1") { Agents = new(FakeAgentDirectory.Hodor) };
        s.Report("W1", "Hodor", feature: F004);
        s.Clock.Advance(TimeSpan.FromMinutes(2));
        s.Report("W1", "Hodor", kind: "question", feature: F004, message: "Which layout?");
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        var row = s.Row("Hodor");
        Assert.Equal("waiting_for_decision", (string?)row["state"]);
        Assert.Equal("construction-site:004-map-ui-shell", (string?)row["place"]);
        Assert.True((bool)row["inside_building"]!);
        Assert.Equal("2026-12-16T10:02:00.000Z", (string?)row["since"]);
    }

    [Fact]
    public void US1_5_when_the_developer_answers_the_question_Hodor_returns_to_working()
    {
        using var s = new PresenceScenario("W1") { Agents = new(FakeAgentDirectory.Hodor) };
        s.Report("W1", "Hodor", feature: F004);
        s.Clock.Advance(TimeSpan.FromMinutes(2));
        var question = s.Script.Report("W1", Reports.Make(agent: "Hodor", kind: "question", feature: F004, message: "Which layout?"));
        s.Clock.Advance(TimeSpan.FromMinutes(3));
        var answer = s.Script.Report(
            "main",
            Reports.Make(agent: "Commander", actor: "commander", kind: "answer", version: 2, message: "The grid.", detailJson: $$"""{"question_id":{{(long)question["event_id"]!}}}"""));
        Assert.Equal("stored", (string?)answer["status"]);
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        var row = s.Row("Hodor");
        Assert.Equal("working", (string?)row["state"]);
        Assert.Equal("construction-site:004-map-ui-shell", (string?)row["place"]);
        Assert.Equal("2026-12-16T10:05:00.000Z", (string?)row["since"]);
    }

    [Fact]
    public void US1_5_an_answer_to_another_question_leaves_Hodor_waiting()
    {
        using var s = new PresenceScenario("W1") { Agents = new(FakeAgentDirectory.Hodor) };
        var other = s.Script.Report("W1", Reports.Make(agent: "Wright", kind: "question", placeType: "farm"));
        s.Report("W1", "Hodor", feature: F004);
        s.Report("W1", "Hodor", kind: "question", feature: F004);
        s.Script.Report(
            "main",
            Reports.Make(agent: "Commander", actor: "commander", kind: "answer", version: 2, detailJson: $$"""{"question_id":{{(long)other["event_id"]!}}}"""));
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        Assert.Equal("waiting_for_decision", (string?)s.Row("Hodor")["state"]);
    }

    [Fact]
    public void US1_5_a_question_that_is_a_typed_request_is_not_a_developer_question_and_the_agent_keeps_working()
    {
        using var s = new PresenceScenario("W1") { Agents = new(FakeAgentDirectory.Hodor) };
        s.Report("W1", "Hodor", feature: F004);
        s.Clock.Advance(TimeSpan.FromMinutes(2));
        s.Report("W1", "Hodor", kind: "question", feature: F004, detailJson: """{"request":"download"}""");

        Assert.Equal("working", (string?)s.Row("Hodor")["state"]);
    }

    [Fact]
    public void US1_5_a_later_progress_report_after_a_question_shows_the_agent_working_again()
    {
        using var s = new PresenceScenario("W1") { Agents = new(FakeAgentDirectory.Hodor) };
        s.Report("W1", "Hodor", feature: F004);
        s.Clock.Advance(TimeSpan.FromMinutes(2));
        s.Report("W1", "Hodor", kind: "question", feature: F004);
        s.Clock.Advance(TimeSpan.FromMinutes(2));
        s.Report("W1", "Hodor", kind: "progress", feature: F004);

        var row = s.Row("Hodor");
        Assert.Equal("working", (string?)row["state"]);
        Assert.Equal("2026-12-16T10:04:00.000Z", (string?)row["since"]);
    }

    [Fact]
    public void US1_6_Wright_goes_to_the_place_type_each_report_names()
    {
        using var s = new PresenceScenario("W1") { Agents = new(FakeAgentDirectory.Wright) };
        s.Report("W1", "Wright", kind: "progress", placeType: "farm");
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        var atFarm = s.Row("Wright");
        Assert.Equal("farm", (string?)atFarm["place"]);
        Assert.False((bool)atFarm["inside_building"]!);

        s.Report("W1", "Wright", kind: "progress", placeType: "Architecture Place");
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        var atArchitecture = s.Row("Wright");
        Assert.Equal("architecture-place", (string?)atArchitecture["place"]);
        Assert.True((bool)atArchitecture["inside_building"]!);
        Assert.Null((string?)atArchitecture["note"]);
    }

    [Fact]
    public void US1_6_with_several_types_a_report_without_place_type_leaves_the_agent_at_its_house_with_a_note()
    {
        using var s = new PresenceScenario("W1") { Agents = new(FakeAgentDirectory.Wright) };
        s.Report("W1", "Wright", kind: "progress");

        var row = s.Row("Wright");
        Assert.True((bool)row["at_house"]!);
        Assert.Null((string?)row["place"]);
        Assert.Equal("several workplace types; the report names none", (string?)row["note"]);
    }

    [Fact]
    public void A_type_not_in_the_agents_Workplace_list_leaves_it_at_its_house_with_a_note()
    {
        using var s = new PresenceScenario("W1") { Agents = new(FakeAgentDirectory.Hodor) };
        s.Report("W1", "Hodor", feature: F004, placeType: "farm");

        var row = s.Row("Hodor");
        Assert.True((bool)row["at_house"]!);
        Assert.Null((string?)row["place"]);
        Assert.Equal("type not in this agent's Workplace list", (string?)row["note"]);
    }

    [Fact]
    public void A_feature_with_no_spec_is_shown_at_a_generic_spot_with_a_note_and_no_building()
    {
        using var s = new PresenceScenario("W1") { Agents = new(FakeAgentDirectory.Hodor) };
        s.Report("W1", "Hodor", feature: "099-no-such-spec");
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        var row = s.Row("Hodor");
        Assert.Equal("construction-site:099-no-such-spec", (string?)row["place"]);
        Assert.False((bool)row["inside_building"]!);
        Assert.Equal("no spec for 099-no-such-spec", (string?)row["note"]);
    }
}
