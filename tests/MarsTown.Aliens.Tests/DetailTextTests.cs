using System.Text.Json.Nodes;
using MarsTown.Aliens.Tests.Harness;

namespace MarsTown.Aliens.Tests;

/// <summary>
/// How the projection and the lost-alien closer read a detail's text fields: only a JSON string counts, so the
/// closer goes by the game's own readable run and the projection keeps no bug id that is not a string.
/// </summary>
public sealed class DetailTextTests : IDisposable
{
    private readonly AlienStore s = new();

    public void Dispose() => s.Dispose();

    private LostAlienCloser Closer() => new(s.Store(), s.Clock);

    [Fact]
    public void An_agents_readable_test_run_is_not_the_games_run_so_nothing_is_closed()
    {
        s.Report(Reports.BugFound(new Bug("B1")));
        s.Report(Reports.AgentResults(new Result("N.C.Other", "green")));

        Assert.Empty(Closer().Close());
    }

    [Fact]
    public void The_games_unreadable_run_closes_nothing_and_its_readable_run_closes_the_alien()
    {
        var report = s.Report(Reports.BugFound(new Bug("B1")));
        s.Report(Reports.GameUnreadable(1));

        Assert.Empty(Closer().Close());

        s.Report(Reports.GameResults(2));

        Assert.Equal([$"{report}-0"], Closer().Close());
    }

    [Fact]
    public void A_bug_whose_id_is_not_a_string_gives_an_alien_with_no_bug_id()
    {
        var events = new EventScript();
        var report = Reports.BugFound(new Bug("B1", "x", "N.C.M"));
        report["detail"]!["bugs"]![0]!["id"] = 7;
        events.Add(report);

        var alien = Assert.Single(events.Project().Aliens);

        Assert.Null(alien.BugId);
        Assert.Equal("N.C.M", alien.Test);
    }

    [Fact]
    public void A_test_run_whose_source_is_not_a_string_does_not_mark_its_worktree_stale()
    {
        var events = new EventScript();
        var unreadable = Reports.GameUnreadable(1);
        unreadable["detail"]!["source"] = new JsonArray("game");
        events.Add(unreadable);

        Assert.Empty(events.Project().StaleWorktrees);
    }
}
