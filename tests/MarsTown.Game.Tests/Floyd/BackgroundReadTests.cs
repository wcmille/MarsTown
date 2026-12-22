using MarsTown.Game.Menu;
using MarsTown.Presence;

namespace MarsTown.Game.Tests.Floyd;

/// <summary>
/// Performance G1: the colony read every 2 s runs on the session's runner, not on the game thread; an update only picks
/// up a finished read, and never starts a second one while one is in flight.
/// </summary>
public sealed class BackgroundReadTests
{
    private static readonly string Colony = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "three-specs.json"));

    private readonly HeldWork work = new();
    private int reads;
    private int presenceReads;

    private MapSession Session() => new(
        () =>
        {
            reads++;
            return new ColonySnapshot(Colony, "[]");
        },
        () =>
        {
            presenceReads++;
            return new PresenceSnapshot(DateTimeOffset.MinValue, [], []);
        })
    { Work = work };

    [Fact]
    public void An_update_starts_the_read_on_the_runner_and_reads_nothing_on_the_game_thread()
    {
        var session = Session();

        session.Update(TimeSpan.Zero, focused: false);

        Assert.Equal((0, 0, 1), (reads, presenceReads, work.Waiting));
        Assert.Empty(session.View.Features);
    }

    [Fact]
    public void A_finished_read_is_applied_by_the_next_update()
    {
        var session = Session();
        session.Update(TimeSpan.Zero, focused: false);

        work.Finish();
        var applied = session.Update(TimeSpan.FromMilliseconds(16), focused: false);

        Assert.True(applied);
        Assert.Equal(3, session.View.Features.Count);
        Assert.Equal(1, session.Reads);
        Assert.Equal(0, work.Waiting);
    }

    [Fact]
    public void No_second_read_starts_while_one_is_in_flight_and_a_focus_meanwhile_reads_once_it_is_in()
    {
        var session = Session();
        session.Update(TimeSpan.Zero, focused: false);

        session.Update(TimeSpan.FromSeconds(1), focused: true);
        session.Update(TimeSpan.FromSeconds(1.2), focused: false);
        Assert.Equal(1, work.Waiting);

        work.Finish();
        session.Update(TimeSpan.FromSeconds(1.5), focused: false);

        Assert.Equal((1, 1), (reads, work.Waiting));
    }

    [Fact]
    public void A_swapped_in_session_reads_on_the_runner_of_the_one_it_replaces()
    {
        var host = new ProjectHost("Alpha", new ProjectSession(Session(), null));
        var next = new MapSession(() => new ColonySnapshot(Colony, "[]"));

        host.Swap("Beta", new ProjectSession(next, null));

        Assert.Same(work, next.Work);
    }

    [Fact]
    public void The_machine_runs_the_reads_in_the_background()
    {
        Assert.Same(BackgroundWork.Instance, GameEnvironment.ForMachine().Work);
    }
}
