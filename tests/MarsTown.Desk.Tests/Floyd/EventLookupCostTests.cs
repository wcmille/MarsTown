using MarsTown.Desk.Tests.Harness;

namespace MarsTown.Desk.Tests.Floyd;

/// <summary>
/// An answer or a merge choice finds its question or request by its event id, so the rows it reads do not grow with
/// the other questions and requests in the store (perf R9), counted by the store.
/// </summary>
public sealed class EventLookupCostTests : IDisposable
{
    private readonly DeskFixture fixture = new();

    public void Dispose() => fixture.Dispose();

    /// <summary>The rows the store read while <paramref name="act"/> ran.</summary>
    private long RowsReadBy(Action act)
    {
        var before = fixture.Store.RowsRead;
        act();
        return fixture.Store.RowsRead - before;
    }

    private long RowsToAnswerWith(int others)
    {
        for (var i = 0; i < others; i++)
        {
            fixture.Question("Hodor", $"other {i}");
        }

        var question = fixture.Question("Hodor", "the one");
        return RowsReadBy(() => Assert.Equal(DeskResult.Done, fixture.Actions().AnswerQuestion(DeskActor.Commander, question, "yes").Status));
    }

    [Fact]
    public void Answering_a_question_reads_only_that_question()
    {
        var few = RowsToAnswerWith(1);

        Assert.Equal(few, RowsToAnswerWith(10));
    }

    private long RowsToAskAboutMergeWith(int decided)
    {
        var desk = fixture.Actions();
        for (var i = 0; i < decided; i++)
        {
            var other = fixture.MergeRequest($"hodor/other-{i}-{decided}");
            Assert.Equal(DeskResult.Done, desk.ApproveMerge(DeskActor.Commander, other, null, confirmed: true).Status);
        }

        var request = fixture.MergeRequest($"hodor/the-one-{decided}");
        return RowsReadBy(() => Assert.Equal(DeskResult.NeedsConfirmation, desk.ApproveMerge(DeskActor.Commander, request, null, confirmed: false).Status));
    }

    [Fact]
    public void A_merge_choice_reads_only_its_request_among_decided_ones()
    {
        var few = RowsToAskAboutMergeWith(1);

        Assert.Equal(few + 1, RowsToAskAboutMergeWith(10)); // the first request is still pending: one more pending row
    }
}
