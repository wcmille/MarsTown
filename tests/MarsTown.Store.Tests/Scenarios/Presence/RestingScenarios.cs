namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>User Story 3 - Idle agents sleep, Picard stays at the center (FR-004, FR-006, research R5).</summary>
public sealed class RestingScenarios
{
    [Fact]
    public void US3_1_with_no_reports_every_agent_sleeps_in_its_house_and_Picard_is_at_the_colony_center()
    {
        using var s = new PresenceScenario();
        s.Report("main", "Watney", kind: "narration", message: "A quiet sol.");

        s.Expect(
            """
            {"at":"2026-12-16T10:00:00.000Z","warnings":[],"rows":[
              {"agent":"Floyd","worktree_path":null,"branch":null,"state":"sleeping","animation":"sleeping","place":null,"at_house":true,"inside_building":false,"walk":null,"since":null,"live":false,"note":null,"label":"Floyd"},
              {"agent":"Hodor","worktree_path":null,"branch":null,"state":"sleeping","animation":"sleeping","place":null,"at_house":true,"inside_building":false,"walk":null,"since":null,"live":false,"note":null,"label":"Hodor"},
              {"agent":"Picard","worktree_path":null,"branch":null,"state":"working","animation":"welding","place":"colony-center","at_house":false,"inside_building":false,"walk":null,"since":null,"live":false,"note":null,"label":"Picard"},
              {"agent":"Wright","worktree_path":null,"branch":null,"state":"sleeping","animation":"sleeping","place":null,"at_house":true,"inside_building":false,"walk":null,"since":null,"live":false,"note":null,"label":"Wright"}]}
            """,
            s.Snapshot());
    }

    [Fact]
    public void US3_2_Picard_silent_past_the_expiry_is_still_at_the_colony_center()
    {
        using var s = new PresenceScenario("W1");
        s.Report("W1", "Picard", kind: "progress", placeType: "colony-center");
        s.Clock.Advance(TimeSpan.FromHours(2));

        var row = s.Row("Picard");
        Assert.Equal("working", (string?)row["state"]);
        Assert.Equal("colony-center", (string?)row["place"]);
        Assert.False((bool)row["at_house"]!);
        Assert.Null(row["walk"]);
    }

    [Fact]
    public void US3_2_Picard_never_walks_in_from_his_house()
    {
        using var s = new PresenceScenario("W1");
        s.Report("W1", "Picard", kind: "started");

        var row = s.Row("Picard");
        Assert.Equal("working", (string?)row["state"]);
        Assert.Null(row["walk"]);
        Assert.True((bool)row["live"]!);
    }

    [Fact]
    public void US3_2_Picard_reporting_done_stays_at_the_colony_center()
    {
        using var s = new PresenceScenario("W1");
        s.Report("W1", "Picard", kind: "started");
        s.Report("W1", "Picard", kind: "done");

        var row = s.Row("Picard");
        Assert.Equal("working", (string?)row["state"]);
        Assert.Equal("colony-center", (string?)row["place"]);
    }

    [Fact]
    public void US3_3_Picard_reporting_a_question_changes_his_state_not_his_place()
    {
        using var s = new PresenceScenario("W1");
        s.Report("W1", "Picard", kind: "question", message: "Merge 004?");
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        var row = s.Row("Picard");
        Assert.Equal("waiting_for_decision", (string?)row["state"]);
        Assert.Equal("colony-center", (string?)row["place"]);
    }

    [Fact]
    public void Edge_a_report_naming_Picard_and_another_place_does_not_move_him()
    {
        using var s = new PresenceScenario("W1");
        s.Report("W1", "Picard", feature: PresenceScenario.Feature004, placeType: "construction-site");
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        var row = s.Row("Picard");
        Assert.Equal("colony-center", (string?)row["place"]);
        Assert.Null((string?)row["note"]);
    }
}
