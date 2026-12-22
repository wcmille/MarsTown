namespace MarsTown.Game.Tests;

/// <summary>Performance: the session reads the colony (git, SQLite) only when a read is due, never for a resize.</summary>
public sealed class MapSessionReadTests
{
    private const string Colony = """{"features":[{"id":"a","tasks_done":2,"tasks_remaining":2}]}""";

    private int reads;

    private MapSession NewSession() => new(() =>
    {
        reads++;
        return new ColonySnapshot(Colony, "[]");
    });

    [Fact]
    public void Resizing_rebuilds_the_scene_from_the_last_read_without_reading_again()
    {
        var session = NewSession();
        session.Update(TimeSpan.Zero, focused: false);

        for (var i = 1; i <= 10; i++)
        {
            session.Resize(800 + (i * 10), 600);
            session.Update(TimeSpan.FromMilliseconds(100 * i), focused: false);
            Assert.Equal(800 + (i * 10), session.Scene.Width);
        }

        Assert.Equal(1, reads);
    }

    [Fact]
    public void A_read_that_finds_nothing_new_keeps_the_same_scene()
    {
        var session = NewSession();
        session.Update(TimeSpan.Zero, focused: false);
        var first = session.Scene;

        Assert.True(session.Update(MapSession.RefreshEvery, focused: false));

        Assert.Equal(2, reads);
        Assert.Equal(2, session.Reads);
        Assert.Same(first, session.Scene);
    }

    [Fact]
    public void A_read_parses_the_colony_and_the_history_once()
    {
        var snapshot = new ColonySnapshot(Colony, """[{"event_id":1,"kind":"started","agent":"Hodor","recorded_at":"t"}]""");
        var session = new MapSession(() => snapshot);

        session.Update(TimeSpan.Zero, focused: false);

        Assert.Same(snapshot.View, session.View);
        Assert.Same(snapshot.History, session.LastHistory);
    }
}
