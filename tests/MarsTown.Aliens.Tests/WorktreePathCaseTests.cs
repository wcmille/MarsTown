using MarsTown.Aliens.Tests.Harness;
using static MarsTown.Aliens.Tests.Harness.EventScript;

namespace MarsTown.Aliens.Tests;

/// <summary>
/// FR-017: a worktree path is compared ignoring case everywhere the aliens look at it: the worktree key, the sites,
/// Floyd's way home, a site's stale mark, its landed bodies and a Floyd looked up by path. The branch is exact.
/// </summary>
public sealed class WorktreePathCaseTests
{
    private static readonly WorktreeKey Upper = new(W1.WorktreePath.ToUpperInvariant(), W1.Branch);

    [Fact]
    public void Worktree_keys_whose_paths_differ_only_in_case_are_equal_and_hash_alike()
    {
        Assert.Equal(W1, Upper);
        Assert.Equal(W1.GetHashCode(), Upper.GetHashCode());
        Assert.NotEqual(W1, new WorktreeKey(W1.WorktreePath, W1.Branch.ToUpperInvariant()));
    }

    [Fact]
    public void Aliens_of_one_path_in_two_cases_share_one_site()
    {
        var events = new EventScript();
        events.Add(Reports.BugFound(new Bug("B1", "x", "N.C.One")));
        events.Add(Reports.BugFound(new Bug("B2", "x", "N.C.Two")), Upper);

        var site = Assert.Single(events.Project().Sites);

        Assert.Equal(2, site.Aliens.Count);
    }

    [Fact]
    public void Floyd_stays_at_his_site_while_his_alien_is_open_under_the_path_in_another_case()
    {
        var events = new EventScript();
        events.Add(Reports.Started(), Upper);
        events.Add(Reports.BugFound(new Bug("B1", "x", "N.C.M")));

        var colony = events.Project();

        Assert.Equal(FloydState.AtSite, colony.FloydOf(W1.WorktreePath));
    }

    [Fact]
    public void A_floyd_is_found_by_his_path_in_another_case()
    {
        var events = new EventScript();
        events.Add(Reports.Started());

        Assert.Equal(FloydState.Hunting, events.Project().FloydOf(Upper.WorktreePath));
    }

    [Fact]
    public void A_site_is_stale_when_the_unreadable_game_run_names_its_path_in_another_case()
    {
        var events = new EventScript();
        events.Add(Reports.AgentResults(new Result("N.C.M", "red")));
        events.Add(Reports.GameUnreadable(1), Upper);

        var site = Assert.Single(AlienSiteLayout.Build(events.Project()).Sites);

        Assert.True(site.Stale);
    }

    [Fact]
    public void Landed_bodies_count_toward_the_site_of_their_path_in_another_case()
    {
        var events = new EventScript();
        events.Add(Reports.Started());
        events.Add(Reports.BugFound(new Bug("B1", "x", "N.C.One")));
        events.Add(Reports.AgentResults(new Result("N.C.One", "green", Commit: "abcdef1")));
        events.Add(Reports.BugFound(new Bug("B2", "x", "N.C.Two")), Upper);

        var site = Assert.Single(AlienProjector.Project(events.Rows, new HashSet<string>(["abcdef1"], StringComparer.Ordinal)).Sites);

        Assert.Equal(1, site.LandedBodies);
        Assert.Single(site.Aliens);
    }
}
