using System.Text.Json.Nodes;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Scenarios.TemplateV2;

/// <summary>Contract section 7: the views of the current picture added by version 2, and the presence changes.</summary>
public sealed class ViewTests
{
    [Fact]
    public void Open_questions_lists_desk_questions_without_an_answer_and_never_typed_requests()
    {
        using var s = new TempStore();
        s.Report(Reports.Make(agent: "Hodor", kind: "question", message: "v1 question"));
        s.Report(V2Cases.Make("question", null, agent: "Wright"));
        s.Report(V2Cases.Make("question", """{"request":"download"}""", agent: "Belle"));
        s.Report(V2Cases.Make("question", null, agent: "Floyd"));
        s.Report(Answer(2));

        var open = s.Store().OpenQuestions();

        Assert.Equal("open-questions", open.Query);
        Assert.Equal(new long[] { 1, 4 }, Ids(open));
        Assert.Equal("v1 question", (string?)open.Rows[0]["message"]);
    }

    [Fact]
    public void Pending_decisions_lists_requests_without_approve_or_reject_and_flags_the_deferred()
    {
        using var s = new TempStore();
        s.Report(Request("a"));
        s.Report(Request("b"));
        s.Report(Choice("defer", 1));
        s.Report(Choice("approve", 2));

        var pending = s.Store().PendingDecisions();
        s.Report(Choice("reject", 1));
        var after = s.Store().PendingDecisions();

        Assert.Equal(new long[] { 1 }, Ids(pending));
        Assert.True((bool)pending.Rows[0]["deferred"]!);
        Assert.Equal("a", (string?)pending.Rows[0]["detail"]!["subject"]);
        Assert.Empty(after.Rows);
    }

    [Fact]
    public void A_request_is_deferred_only_when_its_latest_decision_is_a_defer()
    {
        using var s = new TempStore();
        s.Report(Request("a"));
        s.Report(Request("b"));
        s.Report(Choice("defer", 2));

        var pending = s.Store().PendingDecisions().Rows;

        Assert.Equal(new[] { false, true }, pending.Select(r => (bool)r["deferred"]!));
    }

    [Fact]
    public void Decisions_and_pending_actions_show_which_choices_are_actionable_and_acted_on()
    {
        using var s = new TempStore();
        s.Report(Request("a"));
        s.Report(Choice("defer", 1));
        s.Report(Choice("approve", 1));
        s.Report(V2Cases.Make("decision", """{"choice":"back_to_draft","subject":"003-colony-model"}""", agent: "Commander", actor: "commander"));
        s.Report(V2Cases.Make("decision", """{"refused":true,"action":"a","actor":"agent","reason":"r"}""", agent: "Watney", actor: "watney"));

        var decisions = s.Store().Decisions();
        var before = s.Store().PendingActions();
        s.Report(V2Cases.Make("decision_acted", """{"decision_id":3}""", agent: "Picard"));
        var acted = s.Store().Decisions();
        var after = s.Store().PendingActions();

        Assert.Equal(new long[] { 2, 3, 4 }, Ids(decisions));
        Assert.Equal(new[] { false, true, false }, decisions.Rows.Select(r => (bool)r["actionable"]!));
        Assert.All(decisions.Rows, r => Assert.False((bool)r["acted_on"]!));
        Assert.Equal(new long[] { 3 }, Ids(before));
        Assert.True((bool)acted.Rows[1]["acted_on"]!);
        Assert.Empty(after.Rows);
    }

    [Fact]
    public void Subject_state_keeps_the_latest_state_per_subject_and_agent_and_the_history_keeps_all()
    {
        using var s = new TempStore();
        s.Report(State("built", "house", "Ada", "build-house"));
        s.Report(State("destroyed", "house", "Ada", "demolish-house"));
        s.Report(State("built", "house", "Bob", "build-house"));
        s.Report(State("built", "house", "Ada", "build-house"));
        s.Report(State("destroyed", "facility", null, "demolish-facility"));

        var state = s.Store().SubjectState();

        Assert.Equal(
            new[] { "house:Bob:built:3", "house:Ada:built:4", "facility::destroyed:5" },
            state.Rows.Select(r => $"{r["subject"]}:{r["subject_agent"]}:{r["state"]}:{r["event_id"]}"));
        Assert.Equal(5, s.Store().History(new HistoryFilter { Kind = "decision" }).Rows.Count);
    }

    [Theory]
    [InlineData("answer")]
    [InlineData("decision_acted")]
    [InlineData("test_result")]
    [InlineData("alien_closed")]
    [InlineData("resolved")]
    public void Presence_views_skip_kinds_that_are_not_an_agent_at_a_place(string kind)
    {
        using var s = new TempStore();
        s.Report(V2Cases.Make("question", null, agent: "Wright"));
        s.Report(Request("a"));
        s.Report(Choice("approve", 2));
        s.Report(Reports.Make(agent: "Hodor", feature: "002-colony-store"));
        s.Clock.Advance(TimeSpan.FromMinutes(5));
        s.Report(Skipped(kind));

        var now = s.Store().AgentsNow().Rows.Single(r => (string)r["agent"]! == "Hodor");
        var on = s.Store().OnFeature("002-colony-store").Rows.Single(r => (string)r["agent"]! == "Hodor");

        Assert.Equal("started", (string?)now["kind"]);
        Assert.Equal("2026-12-16T10:00:00.000Z", (string?)on["last_report_at"]);
    }

    [Theory]
    [InlineData("suggestion", """{"id":"x1","title":"t"}""")]
    [InlineData("finding", """{"id":"s1","title":"t"}""")]
    [InlineData("decision_request", """{"subject_kind":"merge","subject":"b"}""")]
    public void Presence_views_count_suggestions_findings_and_decision_requests(string kind, string detail)
    {
        using var s = new TempStore();

        s.Report(Reports.Make(agent: "Xavier", kind: kind, version: 2, feature: "014-remaining-workplaces", detailJson: detail));

        Assert.Equal("on it", s.Store().OnFeature("014-remaining-workplaces").Answer);
        Assert.Equal("on it", s.Store().InWorktree(s.WorktreePath).Answer);
        Assert.Equal(kind, (string?)Assert.Single(s.Store().AgentsNow().Rows)["kind"]);
    }

    [Fact]
    public void A_newer_version_question_is_skipped_by_open_questions()
    {
        using var s = new TempStore();
        s.Report(V2Cases.Make("question", null));
        using (var db = s.OpenDatabase())
        {
            DirectSql.Execute(db, "INSERT INTO template_versions (version) VALUES (3);");
            DirectSql.Insert(db, s.WorktreePath, "b1", Reports.Make(kind: "question", version: 3));
        }

        var open = s.Store().OpenQuestions().ToJson();

        JsonAssert.Equal("""[{"event_id":2,"template_version":3}]""", open["skipped"]);
        Assert.Single(open["rows"]!.AsArray());
    }

    [Fact]
    public void The_command_answers_every_new_view_and_filters_history_by_kind()
    {
        using var s = new ScenarioScript("W1");
        Command.Run(s, "W1", "report", "--json", V2Cases.Make("question", null));
        Command.Run(s, "W1", "report", "--json", Request("a"));
        Command.Run(s, "W1", "report", "--json", Choice("approve", 2));
        Command.Run(s, "W1", "report", "--json", State("built", "facility", null, "build-facility"));

        var views = new[] { "open-questions", "pending-decisions", "decisions", "pending-actions", "subject-state" }
            .ToDictionary(v => v, v => Command.Run(s, "main", "query", "--view", v));
        var kind = Command.Run(s, "main", "query", "--history", "--kind", "decision_request");
        var badKind = Command.Run(s, "main", "query", "--history", "--kind", "dance");

        Assert.All(views, v => Assert.Equal((0, "ok", v.Key), (v.Value.Exit, (string?)v.Value.Json["status"], (string?)v.Value.Json["query"])));
        Assert.Equal(new[] { 1, 0, 1, 1, 1 }, views.Values.Select(v => v.Json["rows"]!.AsArray().Count));
        Assert.Equal(new long[] { 2 }, kind.Json["rows"]!.AsArray().Select(r => (long)r!["event_id"]!));
        Assert.Equal(2, badKind.Exit);
        Assert.StartsWith("unknown kind 'dance'", (string?)badKind.Json["message"], StringComparison.Ordinal);
    }

    private static long[] Ids(QueryResult result) => [.. result.Rows.Select(r => (long)r["event_id"]!)];

    private static string Answer(long question) =>
        V2Cases.Make("answer", $$"""{"question_id":{{question}}}""", agent: "Commander", actor: "commander");

    private static string Request(string branch) =>
        V2Cases.Make("decision_request", $$"""{"subject_kind":"merge","subject":"{{branch}}"}""", agent: "Picard");

    private static string Choice(string choice, long request) =>
        V2Cases.Make("decision", $$"""{"choice":"{{choice}}","request_id":{{request}}}""", agent: "Commander", actor: "commander");

    private static string State(string state, string subject, string? agent, string action)
    {
        var detail = new JsonObject { ["state"] = state, ["subject"] = subject, ["action"] = action, ["result"] = "done" };
        if (agent is not null)
        {
            detail["agent"] = agent;
        }

        return V2Cases.Make("decision", detail.ToJsonString(), agent: "Commander", actor: "commander");
    }

    private static string Skipped(string kind) => kind switch
    {
        "answer" => Reports.Make(agent: "Hodor", kind: "answer", version: 2, feature: "002-colony-store", detailJson: """{"question_id":1}"""),
        "decision_acted" => Reports.Make(agent: "Hodor", kind: "decision_acted", version: 2, feature: "002-colony-store", detailJson: """{"decision_id":3}"""),
        "test_result" => Reports.Make(agent: "Hodor", kind: "test_result", version: 2, feature: "002-colony-store", detailJson: """{"source":"agent","outcome":"ok","results":[]}"""),
        "alien_closed" => Reports.Make(agent: "Hodor", kind: "alien_closed", version: 2, feature: "002-colony-store", detailJson: """{"alien":"a1","reason":"lost"}"""),
        _ => Reports.Make(agent: "Hodor", kind: "resolved", version: 2, feature: "002-colony-store", detailJson: """{"ref":"x"}"""),
    };
}
