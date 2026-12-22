using MarsTown.Aliens.Tests.Harness;
using static MarsTown.Aliens.Tests.Harness.EventScript;

namespace MarsTown.Aliens.Tests.Scenarios;

/// <summary>
/// 009 T063 (US6, FR-024 to FR-026, SC-007): a dead alien whose fix commit is on main leaves its site's shapes; it stays
/// in the colony's aliens and history. Nothing else is ever hidden.
/// </summary>
public sealed class LandedBodiesTests
{
    private readonly EventScript events = new();

    private static HashSet<string> Landed(params string[] commits) => new(commits, StringComparer.Ordinal);

    /// <summary>Reports a bug on <paramref name="test"/> and kills it with a green that names <paramref name="commit"/>.</summary>
    private void Killed(string bug, string test, string? commit, WorktreeKey? worktree = null)
    {
        events.Add(Reports.BugFound(new Bug(bug, Test: test)), worktree);
        events.Add(Reports.AgentResults(new Result(test, "red")), worktree);
        events.Add(Reports.AgentResults(new Result(test, "green", Commit: commit)), worktree);
    }

    private AlienSitesView Layout(IReadOnlySet<string>? landed) => AlienSiteLayout.Build(AlienProjector.Project(events.Rows, landed));

    private static List<string> Drawn(AlienSitesView view, int site = 0) => [.. view.Sites[site].Shapes.Select(s => s.AlienId)];

    [Fact]
    public void Sc007_of_two_dead_aliens_only_the_one_whose_fix_is_on_main_leaves_and_both_stay_in_the_data()
    {
        Killed("B1", "N.C.A", "aaa1111");
        Killed("B2", "N.C.B", "bbb2222");
        events.Add(Reports.BugFound(new Bug("O1")));
        var all = events.Project().Aliens;
        var ids = all.Where(a => a.BugId != "O1").Select(a => a.Id).ToList();
        var open = all.Single(a => a.BugId == "O1").Id;

        var colony = AlienProjector.Project(events.Rows, Landed("aaa1111"));

        // The open alien keeps the site listed (a site with only dead aliens is retired at once, 2026-12-22).
        Assert.Equal([open, ids[1]], Drawn(AlienSiteLayout.Build(colony)));
        Assert.Equal(ids, colony.Aliens.Where(a => a.BugId != "O1").Select(a => a.Id));
        Assert.All(colony.Aliens.Where(a => a.BugId != "O1"), a => Assert.Equal(3, a.History.Count));
    }

    [Fact]
    public void Open_wounded_stale_closed_and_commitless_dead_aliens_all_stay_whatever_has_landed()
    {
        events.Add(Reports.BugFound(new Bug("O1"), new Bug("W1", Test: "N.C.W"), new Bug("L1")));
        events.Add(Reports.AgentResults(new Result("N.C.W", "red")));
        events.Add(Reports.GameResults(1, new Result("N.C.Stale", "red")));
        events.Add(Reports.AlienClosed(events.Project().Aliens.Single(a => a.BugId == "L1").Id));
        Killed("D1", "N.C.D", null);
        events.Add(Reports.GameUnreadable(2));
        events.Add(Reports.BugFound(new Bug("O2")));
        var all = Landed("aaa1111", "bbb2222", "ccc3333");

        var without = Layout(null);
        var with = Layout(all);

        Assert.Equal(6, Drawn(with).Count);
        Assert.Equal(Drawn(without), Drawn(with));
        Assert.Contains(with.Sites[0].Shapes, s => s.Stale);
    }

    [Fact]
    public void The_count_label_is_the_same_with_and_without_landed_commits()
    {
        events.Add(Reports.BugFound(new Bug("O1"), new Bug("O2")));
        Killed("B1", "N.C.A", "aaa1111");

        Assert.Equal(Layout(null).Sites[0].OpenWounded, Layout(Landed("aaa1111")).Sites[0].OpenWounded);
        Assert.Equal(2, Layout(Landed("aaa1111")).Sites[0].OpenWounded);
    }

    [Fact]
    public void With_3_active_and_11_dead_of_which_5_landed_the_slots_hold_the_3_active_then_the_6_other_dead()
    {
        for (var i = 0; i < 11; i++)
        {
            Killed($"D{i}", $"N.C.D{i}", i < 5 ? $"aaa000{i}" : $"bbb000{i}");
        }

        events.Add(Reports.BugFound(new Bug("O1"), new Bug("O2"), new Bug("O3")));

        var site = Layout(Landed("aaa0000", "aaa0001", "aaa0002", "aaa0003", "aaa0004")).Sites[0];

        Assert.Equal(9, site.Shapes.Count);
        Assert.Equal([.. Enumerable.Repeat(AlienState.Open, 3), .. Enumerable.Repeat(AlienState.Dead, 6)], site.Shapes.Select(s => s.State));
        Assert.Equal(14, site.Count);
    }

    [Fact]
    public void A_site_whose_only_aliens_have_landed_and_whose_Floyd_is_home_is_not_listed_and_the_next_site_moves_up()
    {
        // W1 has only a landed body. W2 has an open alien and a landed body, so it stays listed.
        Killed("B1", "N.C.A", "aaa1111", W1);
        Killed("C1", "N.C.C", "ccc3333", W2);
        events.Add(Reports.BugFound(new Bug("C2")), W2);

        var landed = Layout(Landed("aaa1111", "ccc3333"));

        Assert.Equal([(W2.WorktreePath, 0, 1)], landed.Sites.Select(s => (s.WorktreePath, s.Index, s.Shapes.Count)));
        Assert.Equal(1, AlienProjector.Project(events.Rows, Landed("aaa1111", "ccc3333")).Sites.Single().LandedBodies);
        // Without the landing, W1's dead-only site is retired at once all the same; W2 keeps its dead body as a shape.
        Assert.Equal([(W2.WorktreePath, 0, 2)], Layout(null).Sites.Select(s => (s.WorktreePath, s.Index, s.Shapes.Count)));
    }

    [Fact]
    public void A_hunting_Floyd_keeps_his_site_with_no_shapes_when_his_only_alien_has_landed()
    {
        Killed("B1", "N.C.A", "aaa1111");
        events.Add(Reports.Started());

        var site = Assert.Single(Layout(Landed("aaa1111")).Sites);

        Assert.Equal((FloydState.Hunting, 0), (site.Floyd, site.Shapes.Count));
    }

    [Fact]
    public void When_a_dead_aliens_test_fails_again_the_new_wounded_alien_stays_and_the_dead_body_follows_its_own_commit()
    {
        Killed("B1", "N.C.A", "aaa1111");
        events.Add(Reports.AgentResults(new Result("N.C.A", "red")));

        var site = Layout(Landed("aaa1111")).Sites[0];

        var shape = Assert.Single(site.Shapes);
        Assert.Equal(AlienState.Wounded, shape.State);
    }

    [Fact]
    public void A_dead_alien_that_died_with_no_commit_leaves_once_a_later_green_names_a_commit_on_main()
    {
        Killed("B1", "N.C.A", null, W1);
        Killed("B2", "N.C.B", null, W1);
        Killed("C1", "N.C.A", null, W2);
        // An open alien in each worktree keeps its site listed (dead-only sites are retired at once).
        events.Add(Reports.BugFound(new Bug("O1")), W1);
        events.Add(Reports.BugFound(new Bug("O2")), W2);
        events.Add(Reports.AgentResults(new Result("N.C.A", "green", Commit: "aaa1111"), new Result("N.C.B", "green", Commit: "bbb2222")), W1);

        var view = Layout(Landed("aaa1111"));

        Assert.Equal([(W1.WorktreePath, 2), (W2.WorktreePath, 2)], view.Sites.Select(s => (s.WorktreePath, s.Shapes.Count)));
        Assert.Equal(3, Layout(null).Sites[0].Shapes.Count);
    }

    [Fact]
    public void The_same_commit_in_two_worktrees_hides_both_bodies_since_a_commit_is_repo_wide()
    {
        Killed("B1", "N.C.A", "aaa1111", W1);
        Killed("C1", "N.C.C", "aaa1111", W2);
        events.Add(Reports.BugFound(new Bug("O1")), W1);
        events.Add(Reports.BugFound(new Bug("O2")), W2);

        var view = Layout(Landed("aaa1111"));

        Assert.All(view.Sites, s => Assert.Equal([AlienState.Open], s.Shapes.Select(x => x.State)));
    }
}
