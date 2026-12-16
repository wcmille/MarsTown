using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Scenarios;

/// <summary>User Story 1 - An agent reports what it is doing.</summary>
public sealed class Us1ReportTests
{
    private const string HodorStarted = """
        {"event_id":1,"recorded_at":"2026-12-16T10:00:00.000Z","worktree_path":"{W1}","branch":"b1",
         "template_version":1,"actor":"agent","agent":"Hodor","kind":"started","feature":"002-colony-store",
         "place_type":null,"message":"building feature 002","detail":null}
        """;

    [Fact]
    public void US1_1_a_report_is_stored_as_one_event_keyed_by_worktree_and_branch_with_content_and_time()
    {
        using var s = new ScenarioScript("W1");

        var stored = s.Report("W1", Reports.Make(feature: "002-colony-store", message: "building feature 002"));

        s.Expect("""{"status":"stored","event_id":1,"recorded_at":"2026-12-16T10:00:00.000Z"}""", stored);
        s.Expect($$"""{"status":"ok","query":"history","rows":[{{HodorStarted}}],"skipped":[]}""", s.History());
    }

    [Fact]
    public void US1_2_a_second_report_appends_and_leaves_the_first_unchanged()
    {
        using var s = new ScenarioScript("W1");
        s.Report("W1", Reports.Make(feature: "002-colony-store", message: "building feature 002"));
        s.Clock.Advance(TimeSpan.FromSeconds(90.25));

        var second = s.Report("W1", Reports.Make(kind: "progress", feature: "002-colony-store", message: "T008 done"));

        s.Expect("""{"status":"stored","event_id":2,"recorded_at":"2026-12-16T10:01:30.250Z"}""", second);
        var rows = s.History()["rows"]!.AsArray();
        Assert.Equal(2, rows.Count);
        s.Expect(HodorStarted, rows[0]);
        Assert.Equal("progress", (string?)rows[1]!["kind"]);
    }

    [Fact]
    public void US1_3_the_template_version_is_kept_with_the_event()
    {
        using var s = new ScenarioScript("W1");

        s.Report("W1", Reports.Make(version: 1));

        Assert.Equal(1L, (long?)s.History()["rows"]![0]!["template_version"]);
        using var db = s.OpenDatabase();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT template_version, json_extract(report, '$.template_version') FROM events";
        using var reader = cmd.ExecuteReader();
        Assert.True(reader.Read());
        Assert.Equal(1L, reader.GetInt64(0));
        Assert.Equal(1L, reader.GetInt64(1));
    }

    [Fact]
    public void US1_4_the_place_type_is_kept_and_returned_and_a_later_type_is_a_new_event()
    {
        using var s = new ScenarioScript("W1");

        s.Report("W1", Reports.Make(agent: "Wright", kind: "progress", placeType: "farm"));
        s.Report("W1", Reports.Make(agent: "Wright", kind: "progress", placeType: "architecture place"));

        var rows = s.History()["rows"]!.AsArray();
        Assert.Equal(2, rows.Count);
        Assert.Equal("farm", (string?)rows[0]!["place_type"]);
        Assert.Equal("architecture place", (string?)rows[1]!["place_type"]);
    }

    [Fact]
    public void US1_5_an_agent_with_no_definition_file_and_a_feature_with_no_spec_are_accepted()
    {
        using var s = new ScenarioScript("W1");

        var stored = s.Report("W1", Reports.Make(agent: "Zorgon", feature: "999-no-such-spec"));

        Assert.Equal("stored", (string?)stored["status"]);
        var row = s.History()["rows"]![0]!;
        Assert.Equal("Zorgon", (string?)row["agent"]);
        Assert.Equal("999-no-such-spec", (string?)row["feature"]);
    }

    [Fact]
    public void A_report_with_a_detail_object_and_actor_is_returned_with_both()
    {
        using var s = new ScenarioScript("W1");

        s.Report("W1", Reports.Make(agent: "Watney", actor: "watney", kind: "narration", detailJson: """{"mood":"good","n":2}"""));

        var row = s.History()["rows"]![0]!;
        Assert.Equal("watney", (string?)row["actor"]);
        JsonAssert.Equal("""{"mood":"good","n":2}""", row["detail"]);
    }
}
