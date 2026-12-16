using MarsTown.Presence;
using MarsTown.Scene;

namespace MarsTown.Game.Tests;

/// <summary>
/// Spec 005 task T016 (FR-014): the window's session diffs each presence snapshot with the one before and keeps the
/// arrival, departure and expiry lines in the ticker; the library keeps no snapshot (research R8).
/// </summary>
public sealed class PresenceTickerTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    private const string Colony = """{"model_version":1,"features":[{"id":"004-map-ui-shell","number":4}]}""";

    private readonly Queue<PresenceSnapshot> snapshots = new();
    private string events = "";

    private static PresenceRow Hodor(AgentState state, string? place) =>
        new("Hodor", "C:/w/1", "b1", state, place, place is null, place is not null, null, null, state != AgentState.Sleeping, null, "Hodor");

    private static PresenceSnapshot At(int seconds, params PresenceRow[] rows) => new(T0.AddSeconds(seconds), rows, []);

    private MapSession Session() => new(() => new ColonySnapshot(Colony, events), () => snapshots.Count > 1 ? snapshots.Dequeue() : snapshots.Peek());

    private static List<string> TickerTexts(MapSession session) =>
        [.. session.Scene.Primitives.OfType<TextPrimitive>().Where(t => t.Part == "ticker_text").Select(t => t.Text)];

    [Fact]
    public void An_arrival_between_two_refreshes_gets_a_ticker_line_that_stays()
    {
        snapshots.Enqueue(At(0, Hodor(AgentState.Sleeping, null)));
        snapshots.Enqueue(At(2, Hodor(AgentState.Working, "construction-site:004-map-ui-shell")));
        var session = Session();

        session.Update(TimeSpan.Zero, focused: false);
        Assert.DoesNotContain(TickerTexts(session), t => t.Contains("arrived", StringComparison.Ordinal));

        session.Update(TimeSpan.FromSeconds(2), focused: false);
        Assert.Contains("Hodor arrived at construction-site:004-map-ui-shell", TickerTexts(session));

        session.Update(TimeSpan.FromSeconds(4), focused: false);
        Assert.Single(TickerTexts(session), t => t == "Hodor arrived at construction-site:004-map-ui-shell");
    }

    [Fact]
    public void Presence_lines_take_their_place_among_the_event_lines_by_time()
    {
        events = """
            [{"id":1,"agent":"Floyd","actor":"agent","kind":"started","recorded_at":"2026-12-16T10:00:01.000Z"},
             {"id":2,"agent":"Floyd","actor":"agent","kind":"progress","recorded_at":"2026-12-16T10:00:03.000Z"}]
            """;
        snapshots.Enqueue(At(0, Hodor(AgentState.Working, "construction-site:004-map-ui-shell")));
        snapshots.Enqueue(At(2, Hodor(AgentState.Walking, null) with { Walk = new Walk("construction-site:004-map-ui-shell", "house:hodor", T0.AddSeconds(2), T0.AddSeconds(12), WalkReason.Expiry) }));
        var session = Session();

        session.Update(TimeSpan.Zero, focused: false);
        session.Update(TimeSpan.FromSeconds(2), focused: false);

        Assert.Equal(
            ["Floyd started work", "Hodor went quiet and walks home from construction-site:004-map-ui-shell", "Floyd reported progress"],
            TickerTexts(session));
    }

    [Fact]
    public void Without_a_presence_source_the_ticker_is_as_before()
    {
        events = """[{"id":1,"agent":"Floyd","actor":"agent","kind":"started","recorded_at":"2026-12-16T10:00:01.000Z"}]""";
        var session = new MapSession(() => new ColonySnapshot(Colony, events));

        session.Update(TimeSpan.Zero, focused: false);

        Assert.Equal(["Floyd started work"], TickerTexts(session));
    }
}
