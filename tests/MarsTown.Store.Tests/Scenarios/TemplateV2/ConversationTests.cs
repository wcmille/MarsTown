using System.Text.Json.Nodes;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Scenarios.TemplateV2;

/// <summary>Contract 4.5 to 4.7 and decision shape 2: questions, answers, merge requests and choices.</summary>
public sealed class ConversationTests
{
    [Theory]
    [MemberData(nameof(V2Cases.ConversationRejected), MemberType = typeof(V2Cases))]
    public void A_malformed_conversation_report_is_rejected_naming_the_key(string name, string report, string field, string message) =>
        V2Run.RejectedByValidator(name, report, field, message);

    [Theory]
    [MemberData(nameof(V2Cases.ConversationAccepted), MemberType = typeof(V2Cases))]
    public void A_valid_conversation_report_is_stored_by_both_paths(string name, string report) =>
        V2Run.AcceptedByBoth(name, report);

    [Fact]
    public void A_desk_question_takes_one_answer_and_a_second_is_already_handled()
    {
        using var s = V2Run.StoreWithOneEvent();
        s.Report("W1", V2Cases.Make("question", null, agent: "Hodor"));

        var first = s.Report("W1", Answer(2));
        var second = s.Report("W1", Answer(2));

        Assert.Equal("stored", (string?)first["status"]);
        AlreadyHandled(second, "detail.question_id", "'detail.question_id' already handled: no open question 2");
    }

    [Theory]
    [InlineData("""{"request":"download"}""")]
    [InlineData(null)]
    public void An_answer_to_a_typed_request_or_to_an_event_that_is_no_question_is_already_handled(string? questionDetail)
    {
        using var s = V2Run.StoreWithOneEvent();
        s.Report("W1", questionDetail is null ? Reports.Make(agent: "Belle", kind: "progress") : V2Cases.Make("question", questionDetail, agent: "Belle"));

        AlreadyHandled(s.Report("W1", Answer(2)), "detail.question_id", "'detail.question_id' already handled: no open question 2");
        AlreadyHandled(s.Report("W1", Answer(1)), "detail.question_id", "'detail.question_id' already handled: no open question 1");
    }

    [Fact]
    public void The_first_approve_or_reject_wins_and_a_defer_never_blocks_or_closes()
    {
        using var s = V2Run.StoreWithOneEvent();
        s.Report("W1", Request("b1"));

        Assert.Equal("stored", Status(s.Report("W1", Choice("defer", 2))));
        Assert.Equal("stored", Status(s.Report("W1", Choice("approve", 2))));
        AlreadyHandled(s.Report("W1", Choice("reject", 2)), "detail.request_id", "'detail.request_id' already handled: no open decision request 2");
        Assert.Equal("stored", Status(s.Report("W1", Choice("defer", 2))));
        AlreadyHandled(s.Report("W1", Choice("approve", 1)), "detail.request_id", "'detail.request_id' already handled: no open decision request 1");
    }

    [Fact]
    public void Decision_acted_needs_an_open_approve_or_reject_and_a_second_is_already_handled()
    {
        using var s = V2Run.StoreWithOneEvent();
        s.Report("W1", Request("b1"));
        s.Report("W1", Choice("defer", 2));
        s.Report("W1", Choice("reject", 2));

        AlreadyHandled(s.Report("W1", Acted(3)), "detail.decision_id", "'detail.decision_id' already handled: no open approve or reject decision 3");
        Assert.Equal("stored", Status(s.Report("W1", Acted(4))));
        AlreadyHandled(s.Report("W1", Acted(4)), "detail.decision_id", "'detail.decision_id' already handled: no open approve or reject decision 4");
        AlreadyHandled(s.Report("W1", Acted(1)), "detail.decision_id", "'detail.decision_id' already handled: no open approve or reject decision 1");
    }

    [Fact]
    public void Two_writers_racing_for_one_question_or_one_request_store_one_and_refuse_the_other()
    {
        using var s = V2Run.StoreWithOneEvent();
        s.Report("W1", V2Cases.Make("question", null));
        s.Report("W1", Request("b1"));

        var answers = Race(s, Answer(2));
        var choices = Race(s, Choice("approve", 3), Choice("reject", 3));

        foreach (var results in new[] { answers, choices })
        {
            Assert.Equal(1, results.Count(r => r is ReportStored));
            var refused = Assert.IsType<ReportRejected>(Assert.Single(results, r => r is ReportRejected));
            Assert.Contains("already handled", refused.Reasons[0].Message, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void A_direct_insert_of_a_second_answer_is_refused_by_the_database()
    {
        using var s = V2Run.StoreWithOneEvent();
        s.Report("W1", V2Cases.Make("question", null));
        s.Report("W1", Answer(2));
        using var db = s.OpenDatabase();

        var error = Assert.Throws<Microsoft.Data.Sqlite.SqliteException>(() => DirectSql.Insert(db, s.Repo.PathOf("W1"), "b1", Answer(2)));

        Assert.Contains("detail.question_id: 'detail.question_id' already handled", error.Message, StringComparison.Ordinal);
    }

    private static string Answer(long question) =>
        V2Cases.Make("answer", $$"""{"question_id":{{question}}}""", agent: "Commander", actor: "commander");

    private static string Request(string branch) =>
        V2Cases.Make("decision_request", $$"""{"subject_kind":"merge","subject":"{{branch}}"}""", agent: "Picard");

    private static string Choice(string choice, long request) =>
        V2Cases.Make("decision", $$"""{"choice":"{{choice}}","request_id":{{request}}}""", agent: "Commander", actor: "commander");

    private static string Acted(long decision) =>
        V2Cases.Make("decision_acted", $$"""{"decision_id":{{decision}}}""", agent: "Picard");

    private static string? Status(JsonObject result) => (string?)result["status"];

    private static void AlreadyHandled(JsonObject result, string field, string message) =>
        JsonAssert.Equal($$"""{"status":"rejected","reasons":[{"field":"{{field}}","message":"{{message}}"}]}""", result);

    /// <summary>Writers starting together, one per report, each with its own store and connection.</summary>
    private static ReportResult[] Race(ScenarioScript s, params string[] reports)
    {
        var all = reports.Length == 1 ? [reports[0], reports[0]] : reports;
        using var start = new Barrier(all.Length);
        var threads = all.Select(report =>
        {
            ReportResult? result = null;
            var thread = new Thread(() =>
            {
                var store = s.Store("W1");
                start.SignalAndWait();
                result = store.Report(report);
            });
            thread.Start();
            return (thread, get: (Func<ReportResult>)(() => result!));
        }).ToList();
        threads.ForEach(t => t.thread.Join());
        return [.. threads.Select(t => t.get())];
    }
}
