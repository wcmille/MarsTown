using System.Text.Json.Nodes;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Scenarios;

/// <summary>User Story 5 - Query the current picture.</summary>
public sealed class Us5ViewsTests
{
    [Fact]
    public void US5_1_agents_now_returns_one_row_per_agent_with_its_latest_report()
    {
        using var s = ThreeAgents();

        var now = s.Query("main", q => q.AgentsNow());

        Assert.Equal("agents-now", (string?)now["query"]);
        var rows = now["rows"]!.AsArray();
        Assert.Equal(new[] { "Floyd", "Hodor", "Wright" }, rows.Select(r => (string)r!["agent"]!));
        Assert.Equal(new[] { "bug 2", "T024", "done" }, rows.Select(r => (string)r!["message"]!));
        s.Expect(
            """
            {"event_id":5,"recorded_at":"2026-12-16T10:04:00.000Z","worktree_path":"{W1}","branch":"b1","template_version":1,
             "actor":"agent","agent":"Hodor","kind":"progress","feature":"002-colony-store","place_type":null,"message":"T024","detail":null}
            """,
            rows[1]);
    }

    [Fact]
    public void US5_2_history_filtered_by_worktree_returns_only_its_events_oldest_first()
    {
        using var s = ThreeAgents();

        var rows = Rows(s, new HistoryFilter { Worktree = s.Repo.PathOf("W1") });

        Assert.Equal(new long[] { 1, 3, 5 }, rows.Select(r => (long)r["event_id"]!));
    }

    [Fact]
    public void US5_3_results_are_JSON_from_the_command()
    {
        using var s = ThreeAgents();

        var view = Command.Run(s, "W2", "query", "--view", "agents-now");
        var history = Command.Run(s, "W2", "query", "--history", "--worktree", s.Repo.PathOf("W1"));

        Assert.Equal((0, "agents-now", 3), (view.Exit, (string?)view.Json["query"], view.Json["rows"]!.AsArray().Count));
        Assert.Equal((0, "history", 3), (history.Exit, (string?)history.Json["query"], history.Json["rows"]!.AsArray().Count));
    }

    [Fact]
    public void History_filters_by_agent_branch_feature_and_place_type_combined_with_and()
    {
        using var s = ThreeAgents();

        Assert.Equal(new long[] { 1, 5 }, Ids(s, new HistoryFilter { Agent = "Hodor" }));
        Assert.Equal(new long[] { 2, 4 }, Ids(s, new HistoryFilter { Branch = "b2" }));
        Assert.Equal(new long[] { 1, 5 }, Ids(s, new HistoryFilter { Feature = "002-colony-store" }));
        Assert.Equal(new long[] { 3, 6 }, Ids(s, new HistoryFilter { PlaceType = "farm" }));
        Assert.Equal(new long[] { 6 }, Ids(s, new HistoryFilter { PlaceType = "farm", Worktree = s.Repo.PathOf("W3") }));
        Assert.Empty(Ids(s, new HistoryFilter { Agent = "Hodor", Branch = "b2" }));
    }

    [Fact]
    public void History_filters_by_agent_without_regard_to_case_because_the_hook_lowercases_names()
    {
        using var s = ThreeAgents();

        Assert.Equal(new long[] { 1, 5 }, Ids(s, new HistoryFilter { Agent = "hodor" }));
        Assert.Equal(new long[] { 1, 5 }, Ids(s, new HistoryFilter { Agent = "HODOR" }));
    }

    [Fact]
    public void History_since_is_inclusive_and_until_is_exclusive()
    {
        using var s = ThreeAgents();
        var t = TestClock.DefaultStart;

        Assert.Equal(new long[] { 3, 4, 5, 6 }, Ids(s, new HistoryFilter { Since = t.AddMinutes(2) }));
        Assert.Equal(new long[] { 1, 2 }, Ids(s, new HistoryFilter { Until = t.AddMinutes(2) }));
        Assert.Equal(new long[] { 3, 4, 5 }, Ids(s, new HistoryFilter { Since = t.AddMinutes(2), Until = t.AddMinutes(5) }));
        Assert.Equal(new long[] { 3, 4, 5 }, Ids(s, new HistoryFilter { Since = t.AddMinutes(2).ToOffset(TimeSpan.FromHours(-7)), Until = t.AddMinutes(5) }));
    }

    [Fact]
    public void The_command_takes_every_history_filter()
    {
        using var s = ThreeAgents();

        var outcome = Command.Run(
            s, "main", "query", "--history", "--agent", "Wright", "--worktree", s.Repo.PathOf("W3"), "--branch", "b3",
            "--place-type", "farm", "--since", "2026-12-16T10:00:00Z", "--until", "2026-12-16T03:10:00-07:00");
        var feature = Command.Run(s, "main", "query", "--history", "--feature", "002-colony-store");

        Assert.Equal(new long[] { 6 }, outcome.Json["rows"]!.AsArray().Select(r => (long)r!["event_id"]!));
        Assert.Equal(new long[] { 1, 5 }, feature.Json["rows"]!.AsArray().Select(r => (long)r!["event_id"]!));
    }

    [Theory]
    [InlineData("unknown view 'map'; views: agents-now, on-feature, in-worktree, spec-status, open-questions, pending-decisions, decisions, pending-actions, subject-state", "--view", "map")]
    [InlineData("'--since' is not a valid time: 'yesterday'", "--history", "--since", "yesterday")]
    [InlineData("'--status' applies only to --view spec-status", "--view", "agents-now", "--status", "Planned")]
    public void Bad_view_or_time_arguments_exit_2(string message, params string[] args)
    {
        using var s = ThreeAgents();

        var outcome = Command.Run(s, "main", ["query", .. args]);

        Assert.Equal(2, outcome.Exit);
        JsonAssert.Equal($$"""{"status":"error","message":"{{message}}"}""", outcome.Json);
    }

    [Fact]
    public void The_on_feature_and_in_worktree_views_list_everyone_present()
    {
        using var s = ThreeAgents();

        var onFeature = Command.Run(s, "main", "query", "--view", "on-feature").Json;
        var inWorktree = Command.Run(s, "main", "query", "--view", "in-worktree").Json;

        Assert.Equal(new[] { "Hodor" }, onFeature["rows"]!.AsArray().Select(r => (string)r!["agent"]!));
        Assert.Equal(new[] { "Floyd", "Hodor", "Wright" }, inWorktree["rows"]!.AsArray().Select(r => (string)r!["agent"]!));
    }

    [Fact]
    public void Events_of_a_newer_template_version_are_listed_under_skipped_and_not_read()
    {
        using var s = ThreeAgents();
        using (var db = s.OpenDatabase())
        {
            DirectSql.Execute(db, "INSERT INTO template_versions (version) VALUES (3);");
            DirectSql.Insert(db, s.Repo.PathOf("W1"), "b1", Reports.Make(agent: "Hodor", feature: "002-colony-store", version: 3));
        }

        const string skipped = """[{"event_id":7,"template_version":3}]""";
        var history = s.History();
        var now = s.Query("main", q => q.AgentsNow());
        s.Clock.UtcNow = DateTimeOffset.UtcNow; // the direct insert is stamped with the database's own time
        var onFeature = s.Query("main", q => q.OnFeature("002-colony-store"));

        Assert.Equal(6, history["rows"]!.AsArray().Count);
        JsonAssert.Equal(skipped, history["skipped"]);
        JsonAssert.Equal(skipped, now["skipped"]);
        Assert.DoesNotContain(now["rows"]!.AsArray(), r => (long)r!["event_id"]! == 7);
        JsonAssert.Equal(skipped, onFeature["skipped"]);
        Assert.Equal("nobody", (string?)onFeature["answer"]);
    }

    /// <summary>
    /// Six events a minute apart: 1 Hodor W1, 2 Floyd W2, 3 Wright W1 farm, 4 Floyd W2, 5 Hodor W1, 6 Wright W3 farm done.
    /// </summary>
    private static ScenarioScript ThreeAgents()
    {
        var s = new ScenarioScript("W1", "W2", "W3");
        (string Worktree, string Report)[] steps =
        [
            ("W1", Reports.Make(agent: "Hodor", feature: "002-colony-store", message: "T022")),
            ("W2", Reports.Make(agent: "Floyd", kind: "bug_found", message: "bug 1")),
            ("W1", Reports.Make(agent: "Wright", kind: "progress", placeType: "farm", message: "hotspots")),
            ("W2", Reports.Make(agent: "Floyd", kind: "bug_found", message: "bug 2")),
            ("W1", Reports.Make(agent: "Hodor", kind: "progress", feature: "002-colony-store", message: "T024")),
            ("W3", Reports.Make(agent: "Wright", kind: "done", placeType: "farm", message: "done")),
        ];
        foreach (var (worktree, report) in steps)
        {
            s.Report(worktree, report);
            s.Clock.Advance(TimeSpan.FromMinutes(1));
        }

        return s;
    }

    private static List<JsonObject> Rows(ScenarioScript s, HistoryFilter filter) =>
        [.. s.Store("main").History(filter).Rows];

    private static long[] Ids(ScenarioScript s, HistoryFilter filter) =>
        [.. Rows(s, filter).Select(r => (long)r["event_id"]!)];
}
