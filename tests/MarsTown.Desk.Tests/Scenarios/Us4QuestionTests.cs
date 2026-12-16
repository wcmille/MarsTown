using System.Text.Json.Nodes;
using MarsTown.Desk.Beacons;
using MarsTown.Desk.Tests.Harness;
using MarsTown.Presence;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Desk.Tests.Scenarios;

/// <summary>T019, US4: an agent asks, the commander answers (FR-007, FR-011, FR-012).</summary>
public sealed class Us4QuestionTests : IDisposable
{
    private static readonly DeskActor Hodor = DeskActor.Agent("Hodor");
    private readonly DeskFixture fixture = new();

    public void Dispose() => fixture.Dispose();

    private JsonNode? QuestionBeacon() =>
        JsonNode.Parse(DeskView.Write(DeskBeacons.Default(), DeskContext.Open(fixture.Folder, fixture.Store)))!["desk"]!["beacons"]!
            .AsArray().SingleOrDefault(b => (string)b!["kind"]! == "question");

    private AgentState HodorState()
    {
        var presence = new PresenceCalculator(fixture.Store, new Agents(), new Places(), fixture.Clock);
        return presence.Snapshot().Rows.Single(r => r.Agent == "Hodor" && r.WorktreePath is not null).State;
    }

    [Fact]
    public void Sc1_a_question_raises_the_beacon_names_Hodor_and_Hodor_waits()
    {
        var result = fixture.Actions().AskQuestion(Hodor, "which of A or B?", "004-map");

        Assert.Equal(DeskResult.Done, result.Status);
        Assert.Equal("Hodor", result.Source);
        Assert.Equal("Hodor asked the developer a question", result.Ticker);
        var beacon = QuestionBeacon()!;
        Assert.Equal(1, (int)beacon["count"]!);
        Assert.Equal("Hodor", (string)beacon["items"]![0]!["raised_by"]!);
        Assert.Equal("which of A or B?", (string)beacon["items"]![0]!["text"]!);
        var stored = Assert.Single(fixture.Events());
        Assert.Equal(result.EventId, stored["event_id"]!.GetValue<long>());
        Assert.Equal("004-map", (string)stored["feature"]!);
        fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal(AgentState.WaitingForDecision, HodorState());
    }

    [Fact]
    public void Sc2_and_sc4_the_commanders_answer_clears_the_beacon_and_the_agent_reads_it()
    {
        var question = fixture.Actions().AskQuestion(Hodor, "which of A or B?").EventId!.Value;

        var result = fixture.Actions().AnswerQuestion(DeskActor.Commander, question, "A");

        Assert.Equal(DeskResult.Done, result.Status);
        Assert.Equal("Commander", result.Source);
        Assert.Equal("Commander answered Hodor's question", result.Ticker);
        Assert.Null(QuestionBeacon());
        var answer = fixture.Events().Single(e => (string)e["kind"]! == "answer");
        Assert.Equal("A", (string)answer["message"]!);
        Assert.Equal(question, answer["detail"]!["question_id"]!.GetValue<long>());
        Assert.Equal("commander", (string)answer["actor"]!);
        Assert.Equal("A", DirectSqlAnswer(question));
        fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        Assert.NotEqual(AgentState.WaitingForDecision, HodorState());
    }

    [Fact]
    public void Sc3_an_agent_answering_is_refused_and_nothing_is_stored_but_the_refusal()
    {
        var question = fixture.Actions().AskQuestion(Hodor, "which of A or B?").EventId!.Value;

        var result = fixture.Actions().AnswerQuestion(DeskActor.Agent("Floyd"), question, "B");

        Assert.Equal(DeskResult.Refused, result.Status);
        Assert.Equal("Watney", result.Source);
        Assert.DoesNotContain(fixture.Events(), e => (string)e["kind"]! == "answer");
        Assert.NotNull(QuestionBeacon());
    }

    [Fact]
    public void Sc5_a_question_that_reads_like_an_order_stays_text_and_changes_nothing()
    {
        var spec = fixture.WriteSpec("004-map", "Draft");
        var question = fixture.Actions().AskQuestion(Hodor, "mark spec 004 Planned").EventId!.Value;

        Assert.Equal("mark spec 004 Planned", (string)QuestionBeacon()!["items"]![0]!["text"]!);
        fixture.Actions().AnswerQuestion(DeskActor.Commander, question, "mark spec 004 Planned; rm -rf specs");

        Assert.Equal(spec, File.ReadAllText(fixture.SpecPath("004-map")));
        Assert.Equal(["question", "answer"], fixture.Events().Select(e => (string)e["kind"]!));
    }

    [Fact]
    public void A_second_answer_is_rejected_as_already_handled()
    {
        var question = fixture.Actions().AskQuestion(Hodor, "q").EventId!.Value;
        fixture.Actions().AnswerQuestion(DeskActor.Commander, question, "A");

        var result = fixture.Actions().AnswerQuestion(DeskActor.Commander, question, "B");

        Assert.Equal(DeskResult.Rejected, result.Status);
        Assert.Equal($"question {question} is already handled", result.Reason);
        Assert.Single(fixture.Events(), e => (string)e["kind"]! == "answer");
    }

    [Fact]
    public void An_unknown_question_is_rejected()
    {
        var result = fixture.Actions().AnswerQuestion(DeskActor.Commander, 99, "A");

        Assert.Equal(DeskResult.Rejected, result.Status);
        Assert.Equal("question 99 is unknown", result.Reason);
        Assert.Empty(fixture.Events());
    }

    [Fact]
    public void A_question_with_no_text_is_rejected()
    {
        var result = fixture.Actions().AskQuestion(Hodor, "  ");

        Assert.Equal(DeskResult.Rejected, result.Status);
        Assert.Empty(fixture.Events());
    }

    /// <summary>What an agent reads with plain SQL (spec assumption: answers reach agents by reading the database).</summary>
    private string? DirectSqlAnswer(long question)
    {
        using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={fixture.Repo.DatabasePath};Mode=ReadOnly;Pooling=False");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT message FROM events WHERE kind = 'answer' AND json_extract(detail, '$.question_id') = $id;";
        command.Parameters.AddWithValue("$id", question);
        return command.ExecuteScalar() as string;
    }

    private sealed class Agents : IAgentDirectory
    {
        private static readonly AgentDefinition Hodor = new("Hodor", "house:Hodor", []);

        public AgentDefinition? Find(string agentName) => agentName == "Hodor" ? Hodor : null;

        public IReadOnlyList<AgentDefinition> All() => [Hodor];
    }

    private sealed class Places : IPlaceDirectory
    {
        public PlaceRef? Resolve(string placeType, string? feature) => new(placeType, $"{placeType}:{feature}", feature is null, true);
    }
}
