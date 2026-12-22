using MarsTown.Scene;

namespace MarsTown.Game.Tests;

/// <summary>
/// The lines a session adds to the colony's ticker: Watney's notes (016 FR-023) and presence lines (005 FR-014), placed
/// among the event lines by time.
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
}
