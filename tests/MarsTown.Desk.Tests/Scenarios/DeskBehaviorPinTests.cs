using System.Text.Json.Nodes;
using MarsTown.Desk.Beacons;
using MarsTown.Desk.Tests.Harness;

namespace MarsTown.Desk.Tests.Scenarios;

/// <summary>
/// T032 (US6): what the desk does today, through <see cref="DeskPanelSession"/> and <see cref="DeskActions"/> with the
/// real store, so the behavior holds while the drawing moves onto the map. Results and data only, never pixels.
/// </summary>
public sealed class DeskBehaviorPinTests : IDisposable
{
    private readonly DeskFixture fixture = new();

    public void Dispose() => fixture.Dispose();

    private JsonNode Desk() => DeskView.Section(DeskBeacons.Default(), DeskContext.Open(fixture.Folder, fixture.Store));

    private static int Count(JsonNode desk, string kind) =>
        (int?)desk["beacons"]!.AsArray().SingleOrDefault(b => (string)b!["kind"]! == kind)?["count"] ?? 0;

    [Fact]
    public void Counts_and_items_per_kind_and_an_empty_desk_says_nothing_is_waiting()
    {
        Assert.True((bool)Desk()["nothing_waiting"]!);

        fixture.WriteSpec("001-a", "Draft");
        fixture.WriteSpec("002-b", "Draft");
        fixture.Question("Hodor", "which of A or B?");
        fixture.MergeRequest("hodor/001-a");
        var desk = Desk();

        Assert.False((bool)desk["nothing_waiting"]!);
        Assert.Equal((2, 1, 1), (Count(desk, "draft-spec"), Count(desk, "question"), Count(desk, "merge")));
        Assert.Equal(["001-a", "002-b"], desk["beacons"]![0]!["items"]!.AsArray().Select(i => (string)i!["ref"]!));
    }

    [Fact]
    public void An_action_asks_first_with_confirmed_false_and_records_only_after_Accept()
    {
        fixture.WriteSpec("001-a", "Draft");
        var session = new DeskPanelSession();
        var calls = new List<bool>();

        var asked = session.Request(c =>
        {
            calls.Add(c);
            return fixture.Actions().MarkPlanned(DeskActor.Commander, "001-a", c);
        });

        Assert.Equal(DeskResult.NeedsConfirmation, asked.Status);
        Assert.Equal([false], calls);
        Assert.Contains("**Status**: Draft", File.ReadAllText(fixture.SpecPath("001-a")), StringComparison.Ordinal);
        var done = session.Accept();
        Assert.Equal([false, true], calls);
        Assert.Equal(DeskResult.Done, done?.Status);
        Assert.Contains("**Status**: Planned", File.ReadAllText(fixture.SpecPath("001-a")), StringComparison.Ordinal);
    }

    [Fact]
    public void Cancel_changes_nothing()
    {
        var request = fixture.MergeRequest("hodor/001-a");
        var session = new DeskPanelSession();
        var before = fixture.Events().Count;

        session.Request(c => fixture.Actions().ApproveMerge(DeskActor.Commander, request, null, c));
        session.Cancel();

        Assert.Null(session.Pending);
        Assert.Null(session.Accept());
        Assert.Equal(before, fixture.Events().Count);
    }

    [Fact]
    public void A_refusal_names_Watney_declining_and_records_no_decision()
    {
        var request = fixture.MergeRequest("hodor/001-a");
        var session = new DeskPanelSession();

        var result = session.Request(c => fixture.Actions().ApproveMerge(DeskActor.Agent("Hodor"), request, null, c));

        Assert.Equal(DeskResult.Refused, result.Status);
        Assert.Null(session.Pending);
        Assert.Contains("Hodor", result.Ticker, StringComparison.Ordinal);
        Assert.Equal("Watney", result.Source);
        Assert.Empty(fixture.Store.Decisions().Rows);
    }

    [Fact]
    public void The_ticker_line_of_a_commander_action_names_the_commander()
    {
        var request = fixture.MergeRequest("hodor/001-a");

        var result = fixture.Actions().DeferMerge(DeskActor.Commander, request, null, confirmed: true);

        Assert.Equal(("done", "commander"), (result.Status, result.Source.ToLowerInvariant()));
    }

    [Fact]
    public void An_item_handled_elsewhere_is_rejected_as_already_handled()
    {
        var request = fixture.MergeRequest("hodor/001-a");
        var session = new DeskPanelSession();
        session.Request(c => fixture.Actions().ApproveMerge(DeskActor.Commander, request, null, c));

        fixture.Actions().RejectMerge(DeskActor.Commander, request, "elsewhere", confirmed: true);
        var late = session.Accept();

        Assert.Equal(DeskResult.Rejected, late?.Status);
        Assert.Single(fixture.Store.Decisions().Rows);
    }
}
