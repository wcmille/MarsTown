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
        Assert.Equal(FloydState.Home, colony.FloydOf(W1.WorktreePath));
        Assert.Equal(0, colony.OpenWoundedCount);
    }

    [Fact]
    public void Us1_sc1_a_hunt_takes_Floyd_out_of_his_house()
    {
        events.Add(Reports.Started());

        var colony = events.Project();

        Assert.Equal(FloydState.Hunting, colony.FloydOf(W1.WorktreePath));
        Assert.Empty(colony.Aliens);
    }

    [Fact]
    public void Us1_sc2_a_report_of_3_bugs_gives_3_open_aliens_each_tied_to_one_bug_and_Floyd_at_the_site()
    {
        events.Add(Reports.Started());
        var report = events.Add(Reports.BugFound(new Bug("B1", "null name"), new Bug("B2", "off by one"), new Bug("B3", "race", "N.C.M")));

        var colony = events.Project();

        Assert.Equal(FloydState.AtSite, colony.FloydOf(W1.WorktreePath));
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
        Assert.Equal(FloydState.Home, colony.FloydOf(W1.WorktreePath));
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

        Assert.Equal(FloydState.Home, colony.FloydOf(W1.WorktreePath));
        Assert.Equal(AlienState.Open, Assert.Single(colony.Aliens).State);
    }

    [Fact]
    public void A_second_start_while_hunting_or_at_the_site_is_ignored()
    {
        events.Add(Reports.Started());
        events.Add(Reports.Started());
        Assert.Equal(FloydState.Hunting, events.Project().FloydOf(W1.WorktreePath));

        events.Add(Reports.BugFound(new Bug("B1")));
        events.Add(Reports.Started());
        Assert.Equal(FloydState.AtSite, events.Project().FloydOf(W1.WorktreePath));
    }

    [Fact]
    public void A_start_after_going_home_is_a_new_hunt()
    {
        events.Add(Reports.Started());
        events.Add(Reports.Done());
        events.Add(Reports.Started());

        Assert.Equal(FloydState.Hunting, events.Project().FloydOf(W1.WorktreePath));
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
        Assert.Equal(FloydState.Home, colony.FloydOf(W1.WorktreePath));
    }

    [Fact]
    public void Another_agents_bug_found_makes_no_alien_and_does_not_move_Floyd()
    {
        events.Add(Reports.BugFoundBy("Hodor", new Bug("B1")));

        var colony = events.Project();

        Assert.Empty(colony.Aliens);
        Assert.Equal(FloydState.Home, colony.FloydOf(W1.WorktreePath));
    }

    // ---- US2: wounded at red, dead at green (T011) ----

    [Fact]
    public void Us2_sc1_a_red_result_for_the_aliens_test_wounds_it()
    {
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.M")));
        var red = events.Add(Reports.AgentResults(new Result("N.C.M", "red")));

        var alien = Assert.Single(events.Project().Aliens);

        Assert.Equal(AlienState.Wounded, alien.State);
        Assert.Equal(new AlienEvent(AlienState.Wounded, red, TimeOf(red)), alien.History[^1]);
    }

    [Fact]
    public void A6_a_red_result_naming_the_bug_gives_the_alien_its_test_and_wounds_it()
    {
        events.Add(Reports.BugFound(new Bug("B1"), new Bug("B2")));
        events.Add(Reports.AgentResults(new Result("N.C.M", "red", "B2")));

        var colony = events.Project();

        Assert.Equal([(null, AlienState.Open), ("N.C.M", AlienState.Wounded)], colony.Aliens.Select(a => (a.Test, a.State)));
    }

    [Fact]
    public void Us2_sc2_a_green_result_kills_a_wounded_alien_and_the_history_has_open_wounded_dead_in_order()
    {
        var report = events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.M")));
        var red = events.Add(Reports.AgentResults(new Result("N.C.M", "red")));
        var green = events.Add(Reports.AgentResults(new Result("N.C.M", "green")));

        var alien = Assert.Single(events.Project().Aliens);

        Assert.Equal(AlienState.Dead, alien.State);
        Assert.Equal(
            [
                new AlienEvent(AlienState.Open, report, TimeOf(report)),
                new AlienEvent(AlienState.Wounded, red, TimeOf(red)),
                new AlienEvent(AlienState.Dead, green, TimeOf(green)),
            ],
            alien.History);
    }

    [Fact]
    public void A4_a_green_result_on_an_open_alien_changes_nothing()
    {
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.M")));
        events.Add(Reports.AgentResults(new Result("N.C.M", "green")));

        var alien = Assert.Single(events.Project().Aliens);

        Assert.Equal(AlienState.Open, alien.State);
        Assert.Single(alien.History);
    }

    [Fact]
    public void Us2_sc3_a_green_result_for_another_bugs_test_leaves_an_alien_with_no_test_open()
    {
        events.Add(Reports.BugFound(new Bug("B1"), new Bug("B2", Test: "N.C.Other")));
        events.Add(Reports.AgentResults(new Result("N.C.Other", "red")));
        events.Add(Reports.AgentResults(new Result("N.C.Other", "green")));

        var colony = events.Project();

        Assert.Equal([AlienState.Open, AlienState.Dead], colony.Aliens.Select(a => a.State));
    }

    [Fact]
    public void A_repeated_red_keeps_the_alien_wounded_with_one_wounded_step()
    {
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.M")));
        events.Add(Reports.AgentResults(new Result("N.C.M", "red")));
        events.Add(Reports.AgentResults(new Result("N.C.M", "red")));

        var alien = Assert.Single(events.Project().Aliens);

        Assert.Equal(AlienState.Wounded, alien.State);
        Assert.Equal([AlienState.Open, AlienState.Wounded], alien.History.Select(h => h.State));
    }

    [Fact]
    public void Us2_sc4_when_all_of_Floyds_aliens_are_dead_Floyd_goes_home()
    {
        events.Add(Reports.Started());
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.A"), new Bug("B2", Test: "N.C.B")));
        events.Add(Reports.AgentResults(new Result("N.C.A", "red"), new Result("N.C.B", "red")));
        events.Add(Reports.AgentResults(new Result("N.C.A", "green")));
        Assert.Equal(FloydState.AtSite, events.Project().FloydOf(W1.WorktreePath));

        events.Add(Reports.AgentResults(new Result("N.C.B", "green")));

        Assert.Equal(FloydState.Home, events.Project().FloydOf(W1.WorktreePath));
    }

    [Fact]
    public void Us2_sc5_a_dead_alien_whose_test_fails_again_gives_a_new_alien_linked_to_it_and_the_dead_one_stays()
    {
        var report = events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.M")));
        events.Add(Reports.AgentResults(new Result("N.C.M", "red")));
        events.Add(Reports.AgentResults(new Result("N.C.M", "green")));
        var again = events.Add(Reports.AgentResults(new Result("N.C.Other", "green"), new Result("N.C.M", "red")));

        var colony = events.Project();

        Assert.Equal(
            [($"{report}-0", AlienState.Dead, (string?)null), ($"{again}-t1", AlienState.Wounded, $"{report}-0")],
            colony.Aliens.Select(a => (a.Id, a.State, a.Previous)));
        Assert.Equal("N.C.M", colony.Aliens[1].Test);
    }

    // ---- US3: failing tests are aliens too (T013) ----

    [Fact]
    public void Us3_sc1_a_red_result_with_no_alien_makes_one_wounded_failing_test_alien()
    {
        var run = events.Add(Reports.GameResults(1, new Result("N.C.Pass", "green"), new Result("N.C.Fail", "red")));

        var alien = Assert.Single(events.Project().Aliens);

        Assert.Equal(
            new Alien($"{run}-t1", W1, AlienSource.FailingTest, null, null, "N.C.Fail", AlienState.Wounded, null, false, NoHistory),
            alien with { History = NoHistory });
        Assert.Equal([new AlienEvent(AlienState.Wounded, run, TimeOf(run))], alien.History);
        Assert.Equal(FloydState.Home, events.Project().FloydOf(W1.WorktreePath));
    }

    [Fact]
    public void Us3_sc2_the_failing_test_alien_dies_when_its_test_goes_green()
    {
        events.Add(Reports.GameResults(1, new Result("N.C.Fail", "red")));
        events.Add(Reports.GameResults(2, new Result("N.C.Fail", "green")));

        Assert.Equal(AlienState.Dead, Assert.Single(events.Project().Aliens).State);
    }

    [Fact]
    public void Us3_sc4_a_failing_test_that_Floyd_named_is_one_alien_not_two()
    {
        var report = events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.Fail")));
        events.Add(Reports.GameResults(1, new Result("N.C.Fail", "red")));

        var alien = Assert.Single(events.Project().Aliens);

        Assert.Equal(($"{report}-0", AlienState.Wounded, AlienSource.FloydReport), (alien.Id, alien.State, alien.Source));
    }

    [Fact]
    public void Fr007_a_bug_naming_the_test_of_an_active_failing_test_alien_is_that_alien_not_a_second()
    {
        var run = events.Add(Reports.GameResults(1, new Result("N.C.Fail", "red")));
        events.Add(Reports.BugFound(new Bug("B1", "the failing one", "N.C.Fail")));

        var colony = events.Project();

        var alien = Assert.Single(colony.Aliens);
        Assert.Equal(($"{run}-t0", "B1", "the failing one", AlienState.Wounded), (alien.Id, alien.BugId, alien.Description, alien.State));
        Assert.Equal(FloydState.AtSite, colony.FloydOf(W1.WorktreePath));
    }

    [Fact]
    public void The_same_failing_test_in_two_worktrees_gives_two_aliens()
    {
        events.Add(Reports.GameResults(1, new Result("N.C.Fail", "red")), W1);
        events.Add(Reports.GameResults(1, new Result("N.C.Fail", "red")), W2);
        events.Add(Reports.GameResults(2, new Result("N.C.Fail", "green")), W1);

        var colony = events.Project();

        Assert.Equal([(W1, AlienState.Dead), (W2, AlienState.Wounded)], colony.Aliens.Select(a => (a.Worktree, a.State)));
    }

    [Fact]
    public void Us3_sc5_a_test_that_no_run_or_report_has_named_red_has_no_alien()
    {
        events.Add(Reports.GameResults(1, new Result("N.C.Pass", "green")));

        Assert.Empty(events.Project().Aliens);
    }

    [Fact]
    public void Fr014_an_unreadable_game_run_marks_failing_test_aliens_stale_and_changes_no_state()
    {
        events.Add(Reports.BugFound(new Bug("B1"), new Bug("B2", Test: "N.C.Floyd")));
        events.Add(Reports.AgentResults(new Result("N.C.Floyd", "red")));
        events.Add(Reports.GameResults(1, new Result("N.C.Fail", "red"), new Result("N.C.Dead", "red")));
        events.Add(Reports.GameResults(2, new Result("N.C.Dead", "green")));
        events.Add(Reports.GameUnreadable(3));

        var colony = events.Project();

        Assert.Equal(
            [(AlienState.Open, false), (AlienState.Wounded, false), (AlienState.Wounded, true), (AlienState.Dead, false)],
            colony.Aliens.Select(a => (a.State, a.Stale)));
        Assert.Equal([W1], colony.StaleWorktrees);
    }

    [Fact]
    public void A_later_readable_game_run_clears_the_stale_mark_and_an_agents_unreadable_report_sets_none()
    {
        events.Add(Reports.GameResults(1, new Result("N.C.Fail", "red")));
        events.Add(Reports.GameUnreadable(2));
        events.Add(Reports.GameResults(3));
        var agentUnreadable = Reports.AgentResults();
        agentUnreadable["detail"]!["outcome"] = "unreadable";
        events.Add(agentUnreadable);

        var colony = events.Project();

        Assert.False(Assert.Single(colony.Aliens).Stale);
        Assert.Empty(colony.StaleWorktrees);
        Assert.Equal(AlienState.Wounded, colony.Aliens[0].State);
    }

    [Fact]
    public void An_unreadable_run_in_one_worktree_does_not_mark_another_stale()
    {
        events.Add(Reports.GameResults(1, new Result("N.C.Fail", "red")), W1);
        events.Add(Reports.GameResults(1, new Result("N.C.Fail", "red")), W2);
        events.Add(Reports.GameUnreadable(2), W2);

        var colony = events.Project();

        Assert.Equal([false, true], colony.Aliens.Select(a => a.Stale));
        Assert.Equal([W2], colony.StaleWorktrees);
    }

    [Fact]
    public void A_renamed_test_is_a_new_alien_and_the_old_one_stays_until_its_own_test_goes_green()
    {
        events.Add(Reports.GameResults(1, new Result("N.C.Old", "red")));
        events.Add(Reports.GameResults(2, new Result("N.C.New", "red")));
        events.Add(Reports.GameResults(3, new Result("N.C.New", "green")));

        Assert.Equal([("N.C.Old", AlienState.Wounded), ("N.C.New", AlienState.Dead)], events.Project().Aliens.Select(a => (a.Test, a.State)));
    }

    [Fact]
    public void A2_the_latest_result_wins_when_the_agent_and_the_game_disagree()
    {
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.M")));
        events.Add(Reports.AgentResults(new Result("N.C.M", "red")));
        events.Add(Reports.GameResults(1, new Result("N.C.M", "green")));

        Assert.Equal(AlienState.Dead, Assert.Single(events.Project().Aliens).State);
    }

    [Fact]
    public void Us3_sc3_the_aliens_of_an_earlier_session_are_the_same_when_projected_again()
    {
        events.Add(Reports.Started());
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.A"), new Bug("B2")));
        events.Add(Reports.GameResults(1, new Result("N.C.A", "red"), new Result("N.C.B", "red")));
        events.Add(Reports.Done());

        var first = events.Project();
        var second = AlienProjector.Project([.. events.Rows]);

        Assert.Equal(Describe(first), Describe(second));
        Assert.Equal(first.FloydOf(W1.WorktreePath), second.FloydOf(W1.WorktreePath));
    }

    [Fact]
    public void Tracked_tests_are_the_tests_of_open_aliens_with_a_test_wounded_aliens_and_stale_aliens()
    {
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.Open"), new Bug("B2")));
        events.Add(Reports.GameResults(1, new Result("N.C.Wounded", "red"), new Result("N.C.Dead", "red"), new Result("N.C.Stale", "red")));
        events.Add(Reports.GameResults(2, new Result("N.C.Dead", "green"), new Result("N.C.Wounded", "red"), new Result("N.C.Stale", "red")));
        events.Add(Reports.GameUnreadable(3));

        var tracked = events.Project().TrackedTests;

        Assert.Equal(["N.C.Open", "N.C.Stale", "N.C.Wounded"], tracked.Order(StringComparer.Ordinal));
    }

    // ---- US5: one attack site per Floyd (T041) ----

    private static readonly WorktreeKey W1Upper = new("C:/REPO/W1", "b1");
    private static readonly WorktreeKey W1Other = new("C:/repo/W1", "b9");

    [Fact]
    public void Us5_a_hunt_in_one_worktree_leaves_the_Floyd_of_another_home()
    {
        events.Add(Reports.Started(), W1);

        var colony = events.Project();

        Assert.Equal(FloydState.Hunting, colony.FloydOf(W1.WorktreePath));
        Assert.Equal(FloydState.Home, colony.FloydOf(W2.WorktreePath));
    }

    [Fact]
    public void Us5_a_second_start_in_the_same_path_is_ignored_and_in_another_path_starts_a_second_hunt()
    {
        events.Add(Reports.Started(), W1);
        events.Add(Reports.BugFound(new Bug("B1")), W1);
        events.Add(Reports.Started(), W1);
        events.Add(Reports.Started(), W2);

        var colony = events.Project();

        Assert.Equal(FloydState.AtSite, colony.FloydOf(W1.WorktreePath));
        Assert.Equal(FloydState.Hunting, colony.FloydOf(W2.WorktreePath));
    }

    [Fact]
    public void Us5_sc1_two_Floyds_with_3_and_2_bugs_give_two_sites_with_their_own_aliens()
    {
        events.Add(Reports.BugFound(new Bug("A1"), new Bug("A2"), new Bug("A3")), W1);
        events.Add(Reports.BugFound(new Bug("B1"), new Bug("B2")), W2);

        var sites = events.Project().Sites;

        Assert.Equal([(W1.WorktreePath, 3, 0), (W2.WorktreePath, 2, 1)], sites.Select(s => (s.WorktreePath, s.Aliens.Count, s.Index)));
        Assert.Empty(sites[0].Aliens.Select(a => a.Id).Intersect(sites[1].Aliens.Select(a => a.Id)));
        Assert.All(sites, s => Assert.Equal(FloydState.AtSite, s.Floyd));
    }

    [Fact]
    public void Us5_paths_differing_only_by_case_and_two_branches_of_one_path_are_one_site_labeled_by_the_latest_branch()
    {
        events.Add(Reports.BugFound(new Bug("A1")), W1);
        events.Add(Reports.BugFound(new Bug("A2")), W1Upper);
        events.Add(Reports.BugFound(new Bug("A3")), W1Other);

        var site = Assert.Single(events.Project().Sites);

        Assert.Equal(3, site.Aliens.Count);
        Assert.Equal("b9", site.Branch);
        Assert.Equal(FloydState.AtSite, events.Project().FloydOf(W1Upper.WorktreePath));
    }

    [Fact]
    public void Us5_sc3_sites_are_in_worktree_path_order_whatever_the_order_of_the_events()
    {
        var w0 = new WorktreeKey("C:/repo/A0", "a");
        events.Add(Reports.BugFound(new Bug("B1")), W2);
        events.Add(Reports.BugFound(new Bug("B1")), W1);
        events.Add(Reports.Started(), w0);

        var colony = events.Project();
        var reversed = AlienProjector.Project([.. events.Rows.Reverse()]);

        Assert.Equal([w0.WorktreePath, W1.WorktreePath, W2.WorktreePath], colony.Sites.Select(s => s.WorktreePath));
        Assert.Equal([0, 1, 2], colony.Sites.Select(s => s.Index));
        Assert.Equal(colony.Sites.Select(s => (s.WorktreePath, s.Index)), reversed.Sites.Select(s => (s.WorktreePath, s.Index)));
    }

    [Fact]
    public void Us5_sc4_a_hunting_Floyd_with_no_alien_has_a_site_with_no_aliens_and_a_Floyd_home_has_none()
    {
        events.Add(Reports.Started(), W1);
        events.Add(Reports.Started(), W2);
        events.Add(Reports.Done(), W2);

        var site = Assert.Single(events.Project().Sites);

        Assert.Equal((W1.WorktreePath, FloydState.Hunting, 0), (site.WorktreePath, site.Floyd, site.Aliens.Count));
    }

    [Fact]
    public void Us5_sc5_a_site_with_only_dead_aliens_and_Floyd_home_is_retired_by_the_next_game_run_and_the_later_sites_move_up()
    {
        events.Add(Reports.BugFound(new Bug("A1", Test: "N.C.A")), W1);
        events.Add(Reports.BugFound(new Bug("B1")), W2);
        events.Add(Reports.AgentResults(new Result("N.C.A", "red")), W1);
        events.Add(Reports.AgentResults(new Result("N.C.A", "green")), W1);

        var before = events.Project();
        Assert.Equal(FloydState.Home, before.FloydOf(W1.WorktreePath));
        Assert.Equal([(W1.WorktreePath, 0), (W2.WorktreePath, 1)], before.Sites.Select(s => (s.WorktreePath, s.Index)));

        events.Add(Reports.GameResults(1), W2);

        var after = events.Project();
        Assert.Equal([(W2.WorktreePath, 0)], after.Sites.Select(s => (s.WorktreePath, s.Index)));
        Assert.Equal(2, after.Aliens.Count);
    }

    [Fact]
    public void Us5_an_open_alien_keeps_its_site_after_a_game_run_and_its_Floyd_home()
    {
        events.Add(Reports.BugFound(new Bug("A1")), W1);
        events.Add(Reports.Done(), W1);
        events.Add(Reports.GameResults(1), W1);

        Assert.Equal(W1.WorktreePath, Assert.Single(events.Project().Sites).WorktreePath);
    }

    [Fact]
    public void Us5_the_failing_test_aliens_of_the_games_worktree_get_a_site_of_their_own()
    {
        events.Add(Reports.BugFound(new Bug("A1")), W1);
        events.Add(Reports.GameResults(1, new Result("N.C.Fail", "red")), W2);

        var sites = events.Project().Sites;

        Assert.Equal([W1.WorktreePath, W2.WorktreePath], sites.Select(s => s.WorktreePath));
        Assert.Equal((FloydState.Home, AlienSource.FailingTest), (sites[1].Floyd, Assert.Single(sites[1].Aliens).Source));
    }

    private static string Describe(AlienColony colony) => string.Join(
        "\n",
        colony.Aliens.Select(a => $"{a.Id}|{a.Worktree}|{a.Source}|{a.BugId}|{a.Test}|{a.State}|{a.Previous}|{a.Stale}|{string.Join(",", a.History)}"));

    [Fact]
    public void A_later_report_adds_its_aliens_after_the_earlier_ones()
    {
        var first = events.Add(Reports.BugFound(new Bug("B1")));
        var second = events.Add(Reports.BugFound(new Bug("B2"), new Bug("B3")));

        Assert.Equal([$"{first}-0", $"{second}-0", $"{second}-1"], events.Project().Aliens.Select(a => a.Id));
    }
}
