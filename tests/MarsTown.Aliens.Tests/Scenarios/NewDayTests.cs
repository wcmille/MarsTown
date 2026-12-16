using MarsTown.Aliens.Tests.Harness;
using MarsTown.Farm.Days;
using MarsTown.Store;
using static MarsTown.Aliens.Tests.Harness.GameDay;

namespace MarsTown.Aliens.Tests.Scenarios;

/// <summary>T022: Start new day (008) with the real store and this feature's adapters (US3 sc.1, sc.2, sc.5, sc.6, FR-014).</summary>
public sealed class NewDayTests : IDisposable
{
    private readonly AlienStore s = new();
    private readonly GameDay day;

    public NewDayTests() => day = new GameDay(s);

    public void Dispose() => s.Dispose();

    private AlienColony Colony() => AlienProjector.Project(StoreEventReader.Read(s.Store()));

    [Fact]
    public async Task Us3_sc1_sc2_a_red_test_with_no_alien_is_a_wounded_alien_after_the_day_and_dies_when_it_goes_green_the_next()
    {
        day.NextRun = [Green("N.C.Pass"), Red("N.C.Fail")];
        Assert.Equal(NewDayResult.StartedOk, (await day.Start()).Result);

        var alien = Assert.Single(Colony().Aliens);
        Assert.Equal((AlienSource.FailingTest, "N.C.Fail", AlienState.Wounded), (alien.Source, alien.Test, alien.State));

        day.NextRun = [Green("N.C.Pass"), Green("N.C.Fail")];
        await day.Start();

        Assert.Equal(AlienState.Dead, Assert.Single(Colony().Aliens).State);
    }

    [Fact]
    public async Task Us3_sc5_a_failing_test_has_no_alien_before_the_day_and_has_one_after()
    {
        Assert.Empty(Colony().Aliens);

        day.NextRun = [Red("N.C.Fail")];
        await day.Start();

        Assert.Single(Colony().Aliens);
    }

    [Fact]
    public async Task Fr014_an_unreadable_run_marks_the_alien_stale_and_keeps_its_state()
    {
        day.NextRun = [Red("N.C.Fail")];
        await day.Start();

        day.NextRun = null;
        await day.Start();

        var alien = Assert.Single(Colony().Aliens);
        Assert.Equal((AlienState.Wounded, true), (alien.State, alien.Stale));
    }

    [Fact]
    public async Task Us3_sc6_an_open_alien_with_no_test_is_closed_as_lost_by_the_day()
    {
        s.Report(Reports.BugFound(new Bug("B1"), new Bug("B2", Test: "N.C.Fail")));
        day.NextRun = [Red("N.C.Fail")];

        await day.Start();

        Assert.Equal([AlienState.ClosedLost, AlienState.Wounded], Colony().Aliens.Select(a => a.State));
    }

    [Fact]
    public async Task Fr022_a_day_in_W1_closes_only_W1s_lost_aliens_and_leaves_W2s_site_as_it_was()
    {
        s.Report(Reports.BugFound(new Bug("A1")), "W1");
        s.Report(Reports.BugFound(new Bug("B1")), "W2");

        await day.Start();

        var colony = Colony();
        Assert.Equal([(s.Worktree("W1").WorktreePath, AlienState.ClosedLost), (s.Worktree("W2").WorktreePath, AlienState.Open)], colony.Aliens.Select(a => (a.Worktree.WorktreePath, a.State)));
        Assert.Equal((FloydState.Home, FloydState.AtSite), (colony.FloydOf(s.Worktree("W1").WorktreePath), colony.FloydOf(s.Worktree("W2").WorktreePath)));
    }

    [Fact]
    public async Task D11_a_site_whose_aliens_died_in_a_day_stays_until_the_next_day_then_is_retired_and_the_next_site_moves_up()
    {
        s.Report(Reports.BugFound(new Bug("A1", Test: "N.C.A")), "W1");
        s.Report(Reports.BugFound(new Bug("B1")), "W2");
        day.NextRun = [Red("N.C.A")];
        await day.Start();
        day.NextRun = [Green("N.C.A")];
        await day.Start();

        Assert.Equal([s.Worktree("W1").WorktreePath, s.Worktree("W2").WorktreePath], Colony().Sites.Select(x => x.WorktreePath));

        await day.Start();

        Assert.Equal([(s.Worktree("W2").WorktreePath, 0)], Colony().Sites.Select(x => (x.WorktreePath, x.Index)));
    }

    [Fact]
    public async Task A_refused_day_and_a_failed_day_change_no_alien()
    {
        s.Report(Reports.BugFound(new Bug("B1")));
        day.NextRun = [Red("N.C.Fail")];
        day.Refused = true;
        await day.Start();
        day.Refused = false;
        day.CodeMetricsFails = true;
        await day.Start();

        Assert.Equal(AlienState.Open, Assert.Single(Colony().Aliens).State);
        Assert.Empty(s.Store().History(new HistoryFilter { Kind = "test_result" }).Rows);
    }
}
