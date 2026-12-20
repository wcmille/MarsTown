using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Scenarios;

/// <summary>User Story 4 - Is anyone already on this?</summary>
public sealed class Us4OnThisTests
{
    private const string Feature = "002-colony-store";

    [Fact]
    public void US4_1_an_agent_that_started_and_did_not_finish_is_named_with_its_worktree_and_last_report_time()
    {
        using var s = new ScenarioScript("W1", "W2");
        s.Report("W1", Reports.Make(agent: "Hodor", feature: Feature));
        s.Clock.Advance(TimeSpan.FromMinutes(5));

        var answer = s.Query("W2", q => q.OnFeature(Feature));

        s.Expect(
            """
            {"status":"ok","query":"on-feature","answer":"on it","skipped":[],
             "rows":[{"event_id":1,"agent":"Hodor","worktree_path":"{W1}","branch":"b1","feature":"002-colony-store","last_report_at":"2026-12-16T10:00:00.000Z"}]}
            """,
            answer);
    }

    [Fact]
    public void US4_2_after_done_nobody_is_on_the_feature()
    {
        using var s = new ScenarioScript("W1", "W2");
        s.Report("W1", Reports.Make(agent: "Hodor", feature: Feature));
        s.Report("W1", Reports.Make(agent: "Hodor", kind: "done", feature: Feature));

        var answer = s.Query("W2", q => q.OnFeature(Feature));

        s.Expect("""{"status":"ok","query":"on-feature","answer":"nobody","rows":[],"skipped":[]}""", answer);
    }

    [Fact]
    public void US4_3_a_feature_nobody_reported_on_has_nobody_on_it_even_before_any_database_exists()
    {
        using var s = new ScenarioScript("W1");
        const string expected = """{"status":"ok","query":"on-feature","answer":"nobody","rows":[],"skipped":[]}""";

        s.Expect(expected, s.Query("W1", q => q.OnFeature("003-colony-model")));
        Assert.False(File.Exists(s.Repo.DatabasePath));

        s.Report("W1", Reports.Make(feature: Feature));
        s.Expect(expected, s.Query("W1", q => q.OnFeature("003-colony-model")));
    }

    [Theory]
    [InlineData(29 * 60 + 59, true)]
    [InlineData(30 * 60, false)]
    [InlineData(30 * 60 - 0.001, true)]
    public void US4_4_a_report_is_present_until_its_age_reaches_30_minutes(double ageSeconds, bool present)
    {
        using var s = new ScenarioScript("W1");
        s.Report("W1", Reports.Make(agent: "Hodor", feature: Feature));
        s.Clock.Advance(TimeSpan.FromSeconds(ageSeconds));

        Assert.Equal(present ? "on it" : "nobody", (string?)s.Query("W1", q => q.OnFeature(Feature))["answer"]);
        Assert.Equal(present ? "on it" : "nobody", (string?)s.Query("W1", q => q.InWorktree(s.Repo.PathOf("W1")))["answer"]);
    }

    [Fact]
    public void Who_is_in_worktree_W_names_the_agents_whose_latest_report_there_is_not_done()
    {
        using var s = new ScenarioScript("W1", "W2");
        s.Report("W1", Reports.Make(agent: "Hodor", feature: Feature));
        s.Report("W2", Reports.Make(agent: "Floyd", kind: "bug_found"));
        s.Report("W1", Reports.Make(agent: "Wright", kind: "progress", placeType: "farm"));
        s.Report("W1", Reports.Make(agent: "Wright", kind: "done"));

        var answer = s.Query("main", q => q.InWorktree(s.Repo.PathOf("W1")));

        s.Expect(
            """
            {"status":"ok","query":"in-worktree","answer":"on it","skipped":[],
             "rows":[{"event_id":1,"agent":"Hodor","worktree_path":"{W1}","branch":"b1","feature":"002-colony-store","last_report_at":"2026-12-16T10:00:00.000Z"}]}
            """,
            answer);
    }

    [Theory]
    [InlineData("question")]
    [InlineData("bug_found")]
    [InlineData("decision")]
    [InlineData("progress")]
    public void A_later_question_bug_or_progress_report_keeps_the_agent_on_and_moves_its_time(string kind)
    {
        using var s = new ScenarioScript("W1");
        s.Report("W1", Reports.Make(agent: "Hodor", feature: Feature));
        s.Clock.Advance(TimeSpan.FromMinutes(20));
        s.Report("W1", Reports.Make(agent: "Hodor", kind: kind, feature: Feature));
        s.Clock.Advance(TimeSpan.FromMinutes(20));

        var row = s.Query("W1", q => q.OnFeature(Feature))["rows"]![0]!;

        Assert.Equal("2026-12-16T10:20:00.000Z", (string?)row["last_report_at"]);
    }

    [Theory]
    [InlineData("narration")]
    [InlineData("spec_status")]
    public void Narration_and_spec_status_reports_neither_put_an_agent_on_a_feature_nor_take_it_off(string kind)
    {
        using var s = new ScenarioScript("W1");
        var detail = kind == "spec_status" ? """{"status":"Planned"}""" : null;
        s.Report("W1", Reports.Make(agent: "Scrooge", kind: kind, feature: "005-agent-presence", detailJson: detail));
        s.Report("W1", Reports.Make(agent: "Hodor", feature: Feature));
        s.Report("W1", Reports.Make(agent: "Hodor", kind: kind, feature: Feature, detailJson: detail));

        Assert.Equal("nobody", (string?)s.Query("W1", q => q.OnFeature("005-agent-presence"))["answer"]);
        var rows = s.Query("W1", q => q.OnFeature(Feature))["rows"]!.AsArray();
        Assert.Equal("2026-12-16T10:00:00.000Z", (string?)Assert.Single(rows)!["last_report_at"]);
    }

    [Fact]
    public void Several_agents_on_one_feature_are_all_named_and_done_on_one_feature_leaves_the_other()
    {
        using var s = new ScenarioScript("W1", "W2");
        s.Report("W2", Reports.Make(agent: "Wright", feature: Feature));
        s.Report("W1", Reports.Make(agent: "Hodor", feature: Feature));
        s.Report("W1", Reports.Make(agent: "Hodor", feature: "003-colony-model"));
        s.Report("W1", Reports.Make(agent: "Hodor", kind: "done", feature: "003-colony-model"));

        var agents = s.Query("main", q => q.OnFeature(Feature))["rows"]!.AsArray().Select(r => (string)r!["agent"]!);

        Assert.Equal(new[] { "Hodor", "Wright" }, agents);
    }

    [Fact]
    public void The_expiry_is_the_one_setting_in_the_store()
    {
        using var s = new ScenarioScript("W1");
        s.Report("W1", Reports.Make(agent: "Hodor", feature: Feature));
        s.Clock.Advance(TimeSpan.FromMinutes(15));
        using (var db = s.OpenDatabase())
        {
            Assert.Equal("30", DirectSql.Scalar(db, "SELECT value FROM settings WHERE key = 'expiry_minutes';"));
            DirectSql.Execute(db, "UPDATE settings SET value = '10' WHERE key = 'expiry_minutes';");
        }

        Assert.Equal("nobody", (string?)s.Query("W1", q => q.OnFeature(Feature))["answer"]);
    }

    [Fact]
    public void Direct_SQL_readers_get_the_same_rule_from_the_views_at_the_database_time()
    {
        using var s = new ScenarioScript("W1");
        s.Clock.UtcNow = DateTimeOffset.UtcNow.AddMinutes(-31);
        s.Report("W1", Reports.Make(agent: "Stale", feature: Feature));
        s.Clock.UtcNow = DateTimeOffset.UtcNow.AddMinutes(-1);
        s.Report("W1", Reports.Make(agent: "Fresh", feature: Feature));
        s.Report("W1", Reports.Make(agent: "Finished", feature: Feature));
        s.Report("W1", Reports.Make(agent: "Finished", kind: "done", feature: Feature));

        using var db = s.OpenDatabase();
        Assert.Equal("Fresh", DirectSql.Scalar(db, "SELECT group_concat(agent) FROM v_on_feature WHERE feature = '002-colony-store';"));
        Assert.Equal("Fresh", DirectSql.Scalar(db, "SELECT group_concat(agent) FROM v_in_worktree;"));
        Assert.Equal(3L, DirectSql.Scalar(db, "SELECT count(*) FROM v_latest_per_agent_feature;"));
    }
}
