using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Scenarios;

/// <summary>User Story 7 - Which specs are Planned?</summary>
public sealed class Us7SpecStatusTests
{
    [Fact]
    public void US7_1_which_specs_are_Planned_lists_only_the_Planned_ones_with_worktree_who_and_when()
    {
        using var s = new ScenarioScript("W1");
        s.Report("W1", Status("001-documentation-trees", "Draft", "developer", "2026-12-15T23:00:00Z"));
        s.Report("W1", Status("002-colony-store", "Planned", "developer", "2026-12-16T01:15:00Z"));

        var planned = s.Query("main", q => q.SpecStatus("Planned"));

        s.Expect(
            """
            {"status":"ok","query":"spec-status","skipped":[],"rows":[
              {"feature":"002-colony-store","status":"Planned","changed_by":"developer","changed_at":"2026-12-16T01:15:00Z",
               "worktree_path":"{W1}","branch":"b1","agent":"Scrooge","recorded_at":"2026-12-16T10:00:00.000Z","event_id":2}]}
            """,
            planned);
    }

    [Fact]
    public void US7_2_a_later_report_changes_the_answer_and_the_earlier_event_stays_in_the_history()
    {
        using var s = new ScenarioScript("W1");
        s.Report("W1", Status("001-documentation-trees", "Draft"));
        s.Report("W1", Status("002-colony-store", "Planned"));
        s.Report("W1", Status("001-documentation-trees", "Planned"));

        var planned = s.Query("main", q => q.SpecStatus("Planned"))["rows"]!.AsArray();
        var history = s.Store("main").History(new HistoryFilter { Feature = "001-documentation-trees" }).Rows;

        Assert.Equal(new[] { "001-documentation-trees", "002-colony-store" }, planned.Select(r => (string)r!["feature"]!));
        Assert.Equal(new[] { "Draft", "Planned" }, history.Select(r => (string)r["detail"]!["status"]!));
    }

    [Fact]
    public void US7_3_a_status_other_than_Draft_or_Planned_is_rejected_naming_the_allowed_statuses()
    {
        using var s = new ScenarioScript("W1");

        var result = s.Report("W1", Status("002-colony-store", "Done"));

        s.Expect(
            """{"status":"rejected","reasons":[{"field":"detail.status","message":"unknown status 'Done'; allowed statuses: Draft, Planned"}]}""",
            result);
    }

    [Fact]
    public void Without_a_status_filter_every_spec_is_listed_with_its_latest_status_and_who_and_when_may_be_absent()
    {
        using var s = new ScenarioScript("W1");
        s.Report("W1", Status("002-colony-store", "Draft"));
        s.Report("W1", Status("001-documentation-trees", "Planned"));
        s.Report("W1", Status("002-colony-store", "Planned"));
        s.Report("W1", Status("003-colony-model", "Draft"));

        var all = s.Query("main", q => q.SpecStatus(null))["rows"]!.AsArray();
        var drafts = s.Query("main", q => q.SpecStatus("Draft"))["rows"]!.AsArray();

        Assert.Equal(new[] { "001-documentation-trees:Planned", "002-colony-store:Planned", "003-colony-model:Draft" },
            all.Select(r => $"{r!["feature"]}:{r["status"]}"));
        Assert.Null(all[0]!["changed_by"]);
        Assert.Null(all[0]!["changed_at"]);
        Assert.Equal(new[] { "003-colony-model" }, drafts.Select(r => (string)r!["feature"]!));
    }

    [Fact]
    public void The_command_answers_which_specs_are_Planned()
    {
        using var s = new ScenarioScript("W1");
        Command.Run(s, "W1", "report", "--json", Status("002-colony-store", "Planned"));
        Command.Run(s, "W1", "report", "--json", Status("001-documentation-trees", "Draft"));

        var outcome = Command.Run(s, "main", "query", "--view", "spec-status", "--status", "Planned");
        var bad = Command.Run(s, "main", "query", "--view", "spec-status", "--status", "Done");

        Assert.Equal(0, outcome.Exit);
        Assert.Equal(new[] { "002-colony-store" }, outcome.Json["rows"]!.AsArray().Select(r => (string)r!["feature"]!));
        Assert.Equal(2, bad.Exit);
        JsonAssert.Equal("""{"status":"error","message":"unknown status 'Done'; allowed statuses: Draft, Planned"}""", bad.Json);
    }

    [Fact]
    public void Direct_SQL_readers_get_the_current_status_from_the_view()
    {
        using var s = new ScenarioScript("W1");
        s.Report("W1", Status("001-documentation-trees", "Draft"));
        s.Report("W1", Status("001-documentation-trees", "Planned"));

        using var db = s.OpenDatabase();

        Assert.Equal("001-documentation-trees:Planned", DirectSql.Scalar(db, "SELECT group_concat(feature || ':' || status) FROM v_spec_status;"));
    }

    [Fact]
    public void Before_any_database_exists_no_spec_is_listed()
    {
        using var s = new ScenarioScript("W1");

        s.Expect("""{"status":"ok","query":"spec-status","rows":[],"skipped":[]}""", s.Query("W1", q => q.SpecStatus("Planned")));
    }

    private static string Status(string feature, string status, string? changedBy = null, string? changedAt = null)
    {
        var detail = new System.Text.Json.Nodes.JsonObject { ["status"] = status };
        if (changedBy is not null)
        {
            detail["changed_by"] = changedBy;
        }

        if (changedAt is not null)
        {
            detail["changed_at"] = changedAt;
        }

        return Reports.Make(agent: "Scrooge", kind: "spec_status", feature: feature, detailJson: detail.ToJsonString());
    }
}
