using MarsTown.Aliens.Tests.Harness;
using static MarsTown.Aliens.Tests.Harness.EventScript;

namespace MarsTown.Aliens.Tests;

/// <summary>The projection of events into aliens and Floyd's hunt, on rows built in memory (data-model.md).</summary>
public sealed class ProjectorTests
{
    private static readonly AlienEvent[] NoHistory = [];

    private readonly EventScript events = new();

    // ---- US1: Floyd finds bugs and the aliens attack (T005) ----

    [Fact]
    public void No_events_give_no_aliens_and_Floyd_home()
    {
        var colony = events.Project();

        Assert.Empty(colony.Aliens);
        Assert.Equal(FloydState.Home, colony.Floyd);
        Assert.Equal(0, colony.OpenWoundedCount);
    }

    [Fact]
    public void Us1_sc1_a_hunt_takes_Floyd_out_of_his_house()
    {
        events.Add(Reports.Started());

        var colony = events.Project();

        Assert.Equal(FloydState.Hunting, colony.Floyd);
        Assert.Empty(colony.Aliens);
    }

    [Fact]
    public void Us1_sc2_a_report_of_3_bugs_gives_3_open_aliens_each_tied_to_one_bug_and_Floyd_at_the_site()
    {
        events.Add(Reports.Started());
        var report = events.Add(Reports.BugFound(new Bug("B1", "null name"), new Bug("B2", "off by one"), new Bug("B3", "race", "N.C.M")));

        var colony = events.Project();

        Assert.Equal(FloydState.AtSite, colony.Floyd);
        Assert.Equal(
            [
                new Alien($"{report}-0", W1, AlienSource.FloydReport, "B1", "null name", null, AlienState.Open, null, false, NoHistory),
                new Alien($"{report}-1", W1, AlienSource.FloydReport, "B2", "off by one", null, AlienState.Open, null, false, NoHistory),
                new Alien($"{report}-2", W1, AlienSource.FloydReport, "B3", "race", "N.C.M", AlienState.Open, null, false, NoHistory),
            ],
            colony.Aliens.Select(a => a with { History = NoHistory }));
        Assert.All(colony.Aliens, a => Assert.Equal([new AlienEvent(AlienState.Open, report, TimeOf(report))], a.History));
        Assert.Equal(3, colony.OpenWoundedCount);
    }

    [Fact]
    public void Us1_sc3_a_report_of_0_bugs_gives_no_alien_and_Floyd_goes_home()
    {
        events.Add(Reports.Started());
        events.Add(Reports.BugFound());

        var colony = events.Project();

        Assert.Empty(colony.Aliens);
        Assert.Equal(FloydState.Home, colony.Floyd);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    public void Sc001_a_report_of_N_bugs_gives_exactly_N_open_aliens(int n)
    {
        events.Add(Reports.BugFound([.. Enumerable.Range(0, n).Select(i => new Bug($"B{i}"))]));

        var colony = events.Project();

        Assert.Equal(n, colony.Aliens.Count(a => a.State == AlienState.Open));
        Assert.Equal(n, colony.Aliens.Count);
    }

    [Fact]
    public void Done_sends_Floyd_home_and_his_aliens_stay_open()
    {
        events.Add(Reports.Started());
        events.Add(Reports.BugFound(new Bug("B1")));
        events.Add(Reports.Done());

        var colony = events.Project();

        Assert.Equal(FloydState.Home, colony.Floyd);
        Assert.Equal(AlienState.Open, Assert.Single(colony.Aliens).State);
    }

    [Fact]
    public void A_second_start_while_hunting_or_at_the_site_is_ignored()
    {
        events.Add(Reports.Started());
        events.Add(Reports.Started());
        Assert.Equal(FloydState.Hunting, events.Project().Floyd);

        events.Add(Reports.BugFound(new Bug("B1")));
        events.Add(Reports.Started());
        Assert.Equal(FloydState.AtSite, events.Project().Floyd);
    }

    [Fact]
    public void A_start_after_going_home_is_a_new_hunt()
    {
        events.Add(Reports.Started());
        events.Add(Reports.Done());
        events.Add(Reports.Started());

        Assert.Equal(FloydState.Hunting, events.Project().Floyd);
    }

    [Fact]
    public void Fr011_the_same_bug_id_in_two_worktrees_gives_two_aliens_keyed_by_worktree_and_branch()
    {
        var one = events.Add(Reports.BugFound(new Bug("B1")), W1);
        var two = events.Add(Reports.BugFound(new Bug("B1")), W2);

        var colony = events.Project();

        Assert.Equal([($"{one}-0", W1), ($"{two}-0", W2)], colony.Aliens.Select(a => (a.Id, a.Worktree)));
    }

    [Fact]
    public void A_version_1_bug_found_is_ignored()
    {
        events.Add(Reports.BugFoundV1());
        events.Add(Reports.BugFoundV1(withDetail: true));

        var colony = events.Project();

        Assert.Empty(colony.Aliens);
        Assert.Equal(FloydState.Home, colony.Floyd);
    }

    [Fact]
    public void Another_agents_bug_found_makes_no_alien_and_does_not_move_Floyd()
    {
        events.Add(Reports.BugFoundBy("Hodor", new Bug("B1")));

        var colony = events.Project();

        Assert.Empty(colony.Aliens);
        Assert.Equal(FloydState.Home, colony.Floyd);
    }

    [Fact]
    public void A_later_report_adds_its_aliens_after_the_earlier_ones()
    {
        var first = events.Add(Reports.BugFound(new Bug("B1")));
        var second = events.Add(Reports.BugFound(new Bug("B2"), new Bug("B3")));

        Assert.Equal([$"{first}-0", $"{second}-0", $"{second}-1"], events.Project().Aliens.Select(a => a.Id));
    }
}
