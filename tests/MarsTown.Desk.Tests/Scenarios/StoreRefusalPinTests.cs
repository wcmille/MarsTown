using MarsTown.Desk.Tests.Harness;
using MarsTown.Store;

namespace MarsTown.Desk.Tests.Scenarios;

/// <summary>
/// Pins what each storing deed answers when the store refuses its report, and the event id it gives when the store
/// takes it: the shape Ask, Answer and the merge choices share after their own checks.
/// </summary>
public sealed class StoreRefusalPinTests : IDisposable
{
    private static readonly string TooLong = new('x', ReportTemplate.MaxMessageLength + 1);
    private readonly DeskFixture fixture = new();

    public void Dispose() => fixture.Dispose();

    private static void AssertRefusedByStore(DeskResult result, string actor, string what)
    {
        Assert.Equal(DeskResult.Rejected, result.Status);
        Assert.StartsWith($"the store refused the {what}: ", result.Reason, StringComparison.Ordinal);
        Assert.Contains("message", result.Reason, StringComparison.Ordinal);
        Assert.Equal(actor, result.Source);
        Assert.Equal($"{actor} could not act: {result.Reason}", result.Ticker);
        Assert.Null(result.EventId);
    }

    [Fact]
    public void A_question_the_store_refuses_is_rejected_with_the_stores_reason()
    {
        var result = fixture.Actions().AskQuestion(DeskActor.Agent("Hodor"), TooLong);

        AssertRefusedByStore(result, "Hodor", "question");
        Assert.Empty(fixture.Events());
    }

    [Fact]
    public void An_answer_the_store_refuses_is_rejected_with_the_stores_reason()
    {
        var question = fixture.Actions().AskQuestion(DeskActor.Agent("Hodor"), "q").EventId!.Value;

        var result = fixture.Actions().AnswerQuestion(DeskActor.Commander, question, TooLong);

        AssertRefusedByStore(result, "Commander", "answer");
        Assert.DoesNotContain(fixture.Events(), e => (string)e["kind"]! == "answer");
    }

    [Fact]
    public void A_merge_choice_the_store_refuses_is_rejected_with_the_stores_reason()
    {
        fixture.Git("branch", "hodor/004-map");
        var request = fixture.MergeRequest("hodor/004-map");

        var result = fixture.Actions().RejectMerge(DeskActor.Commander, request, TooLong, confirmed: true);

        AssertRefusedByStore(result, "Commander", "decision");
        Assert.DoesNotContain(fixture.Events(), e => (string)e["kind"]! == "decision");
    }

    [Fact]
    public void An_answer_gives_the_event_id_it_stored()
    {
        var question = fixture.Actions().AskQuestion(DeskActor.Agent("Hodor"), "q").EventId!.Value;

        var result = fixture.Actions().AnswerQuestion(DeskActor.Commander, question, "A");

        var answer = fixture.Events().Single(e => (string)e["kind"]! == "answer");
        Assert.Equal(answer["event_id"]!.GetValue<long>(), result.EventId);
    }
}
