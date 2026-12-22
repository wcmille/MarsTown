using MarsTown.Presence;
using MarsTown.Scene;
using TickerLine = MarsTown.Scene.TickerLine;

namespace MarsTown.Game.Tests;

/// <summary>
/// The lines a session adds to the colony's ticker: Watney's notes (016 FR-023) and presence lines (005 FR-014), placed
/// among the event lines by time. Pinned through the session before they moved into <see cref="SessionTicker"/>.
/// </summary>
public sealed class SessionTickerTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    private const string Colony = """{"model_version":1,"features":[{"id":"004-map-ui-shell","number":4}]}""";

    private const string Events = """
        [{"id":1,"agent":"Floyd","actor":"agent","kind":"started","recorded_at":"2026-12-16T10:00:01.000Z"},
         {"id":2,"agent":"Floyd","actor":"agent","kind":"progress","recorded_at":"2026-12-16T10:00:03.000Z"}]
        """;

    private sealed class Clock : Store.IClock
    {
        public DateTimeOffset UtcNow { get; set; } = T0;
    }

    private static List<string> TickerTexts(MapSession session) =>
        [.. session.Scene.Primitives.OfType<TextPrimitive>().Where(t => t.Part == "ticker_text").Select(t => t.Text)];

    [Fact]
    public void A_note_takes_its_place_among_the_event_lines_by_the_clocks_time()
    {
        var clock = new Clock { UtcNow = T0.AddSeconds(2) };
        var session = new MapSession(() => new ColonySnapshot(Colony, Events), clock);
        session.Update(TimeSpan.Zero, focused: false);

        session.AddNote("Opened project Beta.");

        Assert.Equal(["Floyd started work", "Opened project Beta.", "Floyd reported progress"], TickerTexts(session));
    }

    [Fact]
    public void A_presence_line_comes_before_a_note_of_the_same_time()
    {
        var ticker = new SessionTicker();
        ticker.ReadPresence(new PresenceSnapshot(T0, [Hodor(AgentState.Sleeping, null)], []));
        ticker.AddNote("a note", T0.AddSeconds(2));
        Assert.True(ticker.ReadPresence(new PresenceSnapshot(T0.AddSeconds(2), [Hodor(AgentState.Working, "construction-site:004-map-ui-shell")], [])));

        Assert.Equal(["Hodor arrived at construction-site:004-map-ui-shell", "a note"], ticker.Merge([]).Select(l => l.Text));
    }

    [Fact]
    public void The_first_snapshot_and_one_with_nothing_new_add_no_line()
    {
        var ticker = new SessionTicker();
        var snapshot = new PresenceSnapshot(T0, [Hodor(AgentState.Sleeping, null)], []);

        Assert.False(ticker.ReadPresence(snapshot));
        Assert.False(ticker.ReadPresence(snapshot with { At = T0.AddSeconds(2) }));
        Assert.Empty(ticker.Merge([]));
    }

    [Fact]
    public void Without_lines_of_its_own_the_colonys_lines_come_back_as_they_are()
    {
        IReadOnlyList<TickerLine> lines = [new TickerLine("Floyd", "2026-12-16T10:00:01.000Z", "Floyd started work", false)];

        Assert.Same(lines, new SessionTicker().Merge(lines));
    }

    [Fact]
    public void The_merge_shows_the_last_MaxLines_by_time()
    {
        var ticker = new SessionTicker();
        for (var i = 0; i <= Ticker.MaxLines; i++)
        {
            ticker.AddNote($"note {i}", T0.AddSeconds(i));
        }

        var merged = ticker.Merge([new TickerLine("Floyd", Store.ColonyStore.FormatTime(T0.AddDays(1)), "late", false)]);

        Assert.Equal(Ticker.MaxLines, merged.Count);
        Assert.Equal("note 2", merged[0].Text);
        Assert.Equal("late", merged[^1].Text);
        Assert.Equal(Ticker.MaxLines, ticker.Merge([]).Count);
        Assert.Equal("note 1", ticker.Merge([])[0].Text);
    }

    private static PresenceRow Hodor(AgentState state, string? place) =>
        new("Hodor", "C:/w/1", "b1", state, place, place is null, place is not null, null, null, state != AgentState.Sleeping, null, "Hodor");
}
