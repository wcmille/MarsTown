using System.Text.Json.Nodes;
using MarsTown.Aliens.Tests.Harness;
using static MarsTown.Aliens.Tests.Harness.EventScript;

namespace MarsTown.Aliens.Tests.Floyd;

/// <summary>Edge-case bugs in <see cref="AlienProjector"/> (data-model.md, FR-011, FR-022).</summary>
public sealed class ProjectorEdgeCaseTests
{
    private readonly EventScript events = new();

    [Fact]
    public void Ignored_started_while_hunting_or_at_site_does_not_overwrite_site_label()
    {
        var w1OtherBranch = new WorktreeKey(W1.WorktreePath, "b2");
        events.Add(Reports.Started(), W1);
        events.Add(Reports.Started(), w1OtherBranch);

        var huntingSite = Assert.Single(events.Project().Sites);
        Assert.Equal((FloydState.Hunting, "b1"), (huntingSite.Floyd, huntingSite.Branch));

        events.Add(Reports.BugFound(new Bug("B1")), W1);
        events.Add(Reports.Started(), w1OtherBranch);

        var atSite = Assert.Single(events.Project().Sites);
        Assert.Equal((FloydState.AtSite, "b1"), (atSite.Floyd, atSite.Branch));
    }

    [Fact]
    public void A_hunting_Floyd_whose_worktree_is_gone_has_no_site()
    {
        // The real store: Floyd's `started` arrived, his `done` never did, and Carol has removed the worktree since.
        events.Add(Reports.Started(), W1);
        events.Add(Reports.Started(), W2);

        var colony = AlienProjector.Project(events.Rows, null, path => path == W2.WorktreePath);

        var site = Assert.Single(colony.Sites);
        Assert.Equal((W2.WorktreePath, FloydState.Hunting), (site.WorktreePath, site.Floyd));
        Assert.Equal(FloydState.Home, colony.FloydOf(W1.WorktreePath));
    }

    [Fact]
    public void A_gone_worktree_keeps_the_site_of_its_open_alien()
    {
        events.Add(Reports.BugFound(new Bug("B1")), W1);

        var site = Assert.Single(AlienProjector.Project(events.Rows, null, _ => false).Sites);

        Assert.Equal((1, FloydState.AtSite), (site.Aliens.Count, site.Floyd));
    }

    [Fact]
    public void Alien_closed_from_another_worktree_closes_the_alien()
    {
        var report = events.Add(Reports.BugFound(new Bug("B1")), W1);
        events.Add(Reports.AlienClosed($"{report}-0"), W2);

        var colony = events.Project();

        Assert.Equal(AlienState.ClosedLost, Assert.Single(colony.Aliens).State);
        Assert.Equal(FloydState.Home, colony.FloydOf(W1.WorktreePath));
    }

    [Fact]
    public void Unreadable_test_result_ignores_any_results_array()
    {
        events.Add(Reports.GameResults(1, new Result("N.C.Fail", "red")));
        var unreadable = Reports.GameUnreadable(2);
        unreadable["detail"]!["results"] = new JsonArray(
            new JsonObject { ["test"] = "N.C.Fail", ["result"] = "green" },
            new JsonObject { ["test"] = "N.C.Other", ["result"] = "red" });
        events.Add(unreadable);

        var alien = Assert.Single(events.Project().Aliens);

        Assert.Equal(("N.C.Fail", AlienState.Wounded, true), (alien.Test, alien.State, alien.Stale));
    }

    [Fact]
    public void A_site_whose_only_alien_was_closed_as_lost_is_retired_at_once()
    {
        var report = events.Add(Reports.BugFound(new Bug("B1")), W1);
        events.Add(Reports.AlienClosed($"{report}-0"), W1);

        Assert.Empty(events.Project().Sites);
    }
}
