using MarsTown.Desk.Tests.Harness;
using MarsTown.Scene;
using MarsTown.Store;

namespace MarsTown.Desk.Tests;

/// <summary>T023 (FR-011): every desk action and every refusal gives a ticker line naming its source, from templates.</summary>
public sealed class TickerTests : IDisposable
{
    private readonly DeskFixture fixture = new();

    public void Dispose() => fixture.Dispose();

    /// <summary>One of each desk action and two refusals, in order, with the source each line must name.</summary>
    private List<(DeskResult Result, string Source)> PlayEveryAction()
    {
        fixture.WriteSpec("004-map", "Draft");
        var desk = fixture.Actions();
        var hodor = DeskActor.Agent("Hodor");
        var ask = desk.AskQuestion(hodor, "which of A or B?");
        var request = fixture.MergeRequest("hodor/004-map");
        var other = fixture.MergeRequest("hodor/005-presence");
        return
        [
            (ask, "Hodor"),
            (desk.AnswerQuestion(DeskActor.Commander, ask.EventId!.Value, "A"), "Commander"),
            (desk.MarkPlanned(DeskActor.Commander, "004-map", confirmed: true), "Commander"),
            (desk.BackToDraft(DeskActor.Commander, "004-map", confirmed: true), "Commander"),
            (desk.DeferMerge(DeskActor.Commander, request, null, confirmed: true), "Commander"),
            (desk.ApproveMerge(DeskActor.Commander, request, null, confirmed: true), "Commander"),
            (desk.RejectMerge(DeskActor.Commander, other, "not yet", confirmed: true), "Commander"),
            (desk.MarkPlanned(hodor, "004-map", confirmed: true), "Watney"),
            (desk.AskQuestion(DeskActor.Watney, "may I?"), "Watney"),
        ];
    }

    [Fact]
    public void Each_action_and_refusal_gives_one_line_with_its_source()
    {
        var played = PlayEveryAction();

        Assert.All(played, p =>
        {
            Assert.Equal(p.Source, p.Result.Source);
            Assert.False(string.IsNullOrWhiteSpace(p.Result.Ticker));
            Assert.DoesNotContain('\n', p.Result.Ticker);
        });
        Assert.All(played.Where(p => p.Source == "Watney"), p => Assert.StartsWith("Watney declined: ", p.Result.Ticker, StringComparison.Ordinal));
    }

    [Fact]
    public void The_game_ticker_has_a_template_line_for_each_desk_kind()
    {
        var question = fixture.Question("Hodor", "q");
        var desk = fixture.Actions();
        desk.AnswerQuestion(DeskActor.Commander, question, "a");
        var request = fixture.MergeRequest("b");
        var decision = desk.ApproveMerge(DeskActor.Commander, request, null, confirmed: true).EventId!.Value;
        fixture.Report(new System.Text.Json.Nodes.JsonObject
        {
            ["template_version"] = 2,
            ["actor"] = "agent",
            ["agent"] = "Picard",
            ["kind"] = "decision_acted",
            ["detail"] = new System.Text.Json.Nodes.JsonObject { ["decision_id"] = decision },
        });
        var history = fixture.Store.History(new HistoryFilter()).ToJson().ToJsonString();

        var texts = Ticker.Lines(Ticker.Read(history)).Select(l => l.Text).ToList();

        Assert.Equal(
            ["Hodor asked a question", "commander answered a question", "Picard asked for a merge decision", "commander recorded a decision", "Picard acted on a decision"],
            texts);
    }

    [Fact]
    public void The_game_ticker_names_the_source_of_every_desk_event_without_a_Claude_session()
    {
        PlayEveryAction();
        var history = fixture.Store.History(new HistoryFilter()).ToJson().ToJsonString();

        var sources = Ticker.Lines(Ticker.Read(history)).Select(l => l.Source).ToList();

        Assert.Equal(
            [
                "Hodor", "Picard", "Picard", "commander", "commander", "commander", "commander", "commander", "commander", "commander", "Watney", "Watney",
            ],
            sources);
    }
}
