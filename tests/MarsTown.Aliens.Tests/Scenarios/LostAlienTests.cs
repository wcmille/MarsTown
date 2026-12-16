using MarsTown.Aliens.Tests.Harness;
using MarsTown.Store;

namespace MarsTown.Aliens.Tests.Scenarios;

/// <summary>T016: the lost-alien closer through the real store (US3 sc.6, A7, contracts/aliens-library.md).</summary>
public sealed class LostAlienTests : IDisposable
{
    private readonly AlienStore s = new();

    public void Dispose() => s.Dispose();

    private LostAlienCloser Closer() => new(s.Store(), s.Clock);

    private AlienColony Colony() => AlienProjector.Project(StoreEventReader.Read(s.Store()));

    private int EventCount() => s.Store().History(new HistoryFilter()).Rows.Count;

    [Fact]
    public void Us3_sc6_an_open_alien_with_no_test_is_closed_as_lost_at_the_next_game_run_and_the_close_is_in_its_history()
    {
        var report = s.Report(Reports.BugFound(new Bug("B1")));
        s.Report(Reports.GameResults(1, new Result("N.C.Other", "green")));

        var closed = Closer().Close();

        Assert.Equal([$"{report}-0"], closed);
        var alien = Assert.Single(Colony().Aliens);
        Assert.Equal(AlienState.ClosedLost, alien.State);
        var close = s.Store().History(new HistoryFilter { Kind = "alien_closed" }).Rows.Single();
        Assert.Equal([AlienState.Open, AlienState.ClosedLost], alien.History.Select(h => h.State));
        Assert.Equal(close["event_id"]!.GetValue<long>(), alien.History[^1].EventId);
    }

    [Fact]
    public void The_close_is_written_by_the_commander_as_MarsTown_with_the_alien_and_the_reason_lost()
    {
        var report = s.Report(Reports.BugFound(new Bug("B1")));
        s.Report(Reports.GameResults(1));

        Closer().Close();

        var close = s.Store().History(new HistoryFilter { Kind = "alien_closed" }).Rows.Single();
        Assert.Equal("commander", close["actor"]!.GetValue<string>());
        Assert.Equal("MarsTown", close["agent"]!.GetValue<string>());
        Assert.Equal($"{report}-0", close["detail"]!["alien"]!.GetValue<string>());
        Assert.Equal("lost", close["detail"]!["reason"]!.GetValue<string>());
        Assert.Equal(s.Worktree().WorktreePath, close["worktree_path"]!.GetValue<string>());
    }

    [Fact]
    public void An_open_alien_with_a_test_a_wounded_alien_and_a_dead_alien_are_not_closed()
    {
        var report = s.Report(Reports.BugFound(new Bug("B1", Test: "N.C.Open"), new Bug("B2", Test: "N.C.Wounded"), new Bug("B3", Test: "N.C.Dead"), new Bug("B4")));
        s.Report(Reports.AgentResults(new Result("N.C.Wounded", "red"), new Result("N.C.Dead", "red")));
        s.Report(Reports.AgentResults(new Result("N.C.Dead", "green")));
        s.Report(Reports.GameResults(1));

        Assert.Equal([$"{report}-3"], Closer().Close());
        Assert.Equal(
            [AlienState.Open, AlienState.Wounded, AlienState.Dead, AlienState.ClosedLost],
            Colony().Aliens.Select(a => a.State));
    }

    [Fact]
    public void A_red_result_naming_the_bug_recorded_before_the_call_keeps_the_alien()
    {
        s.Report(Reports.BugFound(new Bug("B1")));
        s.Report(Reports.GameResults(1, new Result("N.C.New", "red", "B1")));

        Assert.Empty(Closer().Close());
        Assert.Equal(AlienState.Wounded, Assert.Single(Colony().Aliens).State);
    }

    [Fact]
    public void An_alien_reported_after_the_games_latest_run_is_not_closed_until_the_next_day()
    {
        s.Report(Reports.GameResults(1));
        var report = s.Report(Reports.BugFound(new Bug("B1")));

        Assert.Empty(Closer().Close());

        s.Report(Reports.GameResults(2));
        Assert.Equal([$"{report}-0"], Closer().Close());
    }

    [Fact]
    public void Without_a_game_run_nothing_is_closed()
    {
        s.Report(Reports.BugFound(new Bug("B1")));

        Assert.Empty(Closer().Close());
    }

    [Fact]
    public void An_alien_of_another_worktree_is_not_closed_by_this_worktrees_run()
    {
        s.Report(Reports.BugFound(new Bug("B1")), "W2");
        s.Report(Reports.GameResults(1), "W1");

        Assert.Empty(Closer().Close());
    }

    [Fact]
    public void A_second_call_closes_nothing_and_writes_nothing()
    {
        s.Report(Reports.BugFound(new Bug("B1")));
        s.Report(Reports.GameResults(1));
        Assert.Single(Closer().Close());
        var events = EventCount();

        Assert.Empty(Closer().Close());
        Assert.Equal(events, EventCount());
    }

    [Fact]
    public void With_nothing_to_close_no_event_is_written()
    {
        s.Report(Reports.GameResults(1));
        var events = EventCount();

        Assert.Empty(Closer().Close());
        Assert.Equal(events, EventCount());
    }

    [Fact]
    public void Closing_Floyds_last_open_alien_sends_him_home()
    {
        s.Report(Reports.Started());
        s.Report(Reports.BugFound(new Bug("B1")));
        s.Report(Reports.GameResults(1));
        Assert.Equal(FloydState.AtSite, Colony().FloydOf(s.Worktree().WorktreePath));

        Closer().Close();

        Assert.Equal(FloydState.Home, Colony().FloydOf(s.Worktree().WorktreePath));
    }
}
