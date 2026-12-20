using MarsTown.Aliens.Tests.Harness;
using static MarsTown.Aliens.Tests.Harness.EventScript;

namespace MarsTown.Aliens.Tests.Floyd;

/// <summary>
/// Cross-worktree and bug-ID matching in <see cref="AlienProjector"/> for red/green test results (issue #2)
/// and <c>alien_closed</c> events (issue #4).
/// </summary>
public sealed class ProjectorBugMatchingTests
{
    private readonly EventScript events = new();

    // ---- Issue #2: red/green matching by bug ID and across worktrees ----

    [Fact]
    public void Red_adopts_open_alien_with_tentative_test_name_and_updates_test_in_same_worktree()
    {
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.Tentative")), W1);
        events.Add(Reports.AgentResults(new Result("N.C.Actual", "red", "B1")), W1);

        var alien = Assert.Single(events.Project().Aliens);

        Assert.Equal((AlienSource.FloydReport, "N.C.Actual", AlienState.Wounded), (alien.Source, alien.Test, alien.State));
    }

    [Fact]
    public void Red_adopts_open_alien_from_another_worktree_by_bug_id()
    {
        events.Add(Reports.BugFound(new Bug("B1")), W1);
        events.Add(Reports.AgentResults(new Result("N.C.Actual", "red", "B1")), W2);

        var alien = Assert.Single(events.Project().Aliens);

        Assert.Equal((W1, AlienSource.FloydReport, "N.C.Actual", AlienState.Wounded), (alien.Worktree, alien.Source, alien.Test, alien.State));
    }

    [Fact]
    public void Red_adopts_open_alien_from_another_worktree_with_tentative_test_name()
    {
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.Tentative")), W1);
        events.Add(Reports.AgentResults(new Result("N.C.Actual", "red", "B1")), W2);

        var alien = Assert.Single(events.Project().Aliens);

        Assert.Equal((W1, AlienSource.FloydReport, "N.C.Actual", AlienState.Wounded), (alien.Worktree, alien.Source, alien.Test, alien.State));
    }

    [Fact]
    public void Red_prefers_same_worktree_when_both_have_open_alien_with_same_bug_id()
    {
        events.Add(Reports.BugFound(new Bug("B1")), W1);
        events.Add(Reports.BugFound(new Bug("B1")), W2);
        events.Add(Reports.AgentResults(new Result("N.C.Actual", "red", "B1")), W2);

        var aliens = events.Project().Aliens;

        Assert.Equal(
            [(W1, (string?)null, AlienState.Open), (W2, "N.C.Actual", AlienState.Wounded)],
            aliens.Select(a => (a.Worktree, a.Test, a.State)));
    }

    [Fact]
    public void Repeated_red_in_another_worktree_by_bug_id_does_not_duplicate_alien()
    {
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.Tentative")), W1);
        events.Add(Reports.AgentResults(new Result("N.C.Actual", "red", "B1")), W2);
        events.Add(Reports.AgentResults(new Result("N.C.Actual", "red", "B1")), W2);

        var alien = Assert.Single(events.Project().Aliens);

        Assert.Equal(("N.C.Actual", AlienState.Wounded), (alien.Test, alien.State));
        Assert.Equal([AlienState.Open, AlienState.Wounded], alien.History.Select(h => h.State));
    }

    [Fact]
    public void Green_kills_wounded_alien_by_bug_id_when_test_name_differs()
    {
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.Tentative")), W1);
        events.Add(Reports.AgentResults(new Result("N.C.Tentative", "red")), W1);
        events.Add(Reports.AgentResults(new Result("N.C.Actual", "green", Bug: "B1", Commit: "aaa1111")), W1);

        var alien = Assert.Single(events.Project().Aliens);

        Assert.Equal((AlienState.Dead, "aaa1111"), (alien.State, alien.FixCommit));
    }

    [Fact]
    public void Green_kills_wounded_alien_across_worktrees_by_bug_id()
    {
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.Tentative")), W1);
        events.Add(Reports.AgentResults(new Result("N.C.Actual", "red", Bug: "B1")), W2);
        events.Add(Reports.AgentResults(new Result("N.C.Actual", "green", Bug: "B1", Commit: "bbb2222")), W2);

        var alien = Assert.Single(events.Project().Aliens);

        Assert.Equal((W1, AlienState.Dead, "bbb2222"), (alien.Worktree, alien.State, alien.FixCommit));
    }

    [Fact]
    public void Green_prefers_same_worktree_when_both_have_wounded_alien_with_same_bug_id()
    {
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.A")), W1);
        events.Add(Reports.AgentResults(new Result("N.C.A", "red")), W1);
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.B")), W2);
        events.Add(Reports.AgentResults(new Result("N.C.B", "red")), W2);
        events.Add(Reports.AgentResults(new Result("N.C.Other", "green", Bug: "B1", Commit: "ccc3333")), W2);

        var aliens = events.Project().Aliens;

        Assert.Equal(
            [(W1, AlienState.Wounded, (string?)null), (W2, AlienState.Dead, "ccc3333")],
            aliens.Select(a => (a.Worktree, a.State, a.FixCommit)));
    }

    [Fact]
    public void Green_with_commit_and_bug_id_fills_missing_fix_commit_on_dead_alien()
    {
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.Tentative")), W1);
        events.Add(Reports.AgentResults(new Result("N.C.Actual", "red", Bug: "B1")), W2);
        events.Add(Reports.AgentResults(new Result("N.C.Actual", "green", Bug: "B1")), W2);
        events.Add(Reports.AgentResults(new Result("N.C.Actual", "green", Bug: "B1", Commit: "ddd4444")), W2);

        var alien = Assert.Single(events.Project().Aliens);

        Assert.Equal((AlienState.Dead, "ddd4444", 3), (alien.State, alien.FixCommit, alien.History.Count));
    }

    // ---- Issue #4: alien_closed matches by internal ID or bug ID, preferring same worktree ----

    [Fact]
    public void Alien_closed_matches_by_bug_id_in_same_worktree()
    {
        events.Add(Reports.BugFound(new Bug("floyd-3")), W1);
        events.Add(Reports.AlienClosed("floyd-3"), W1);

        var colony = events.Project();

        Assert.Equal(AlienState.ClosedLost, Assert.Single(colony.Aliens).State);
        Assert.Equal(FloydState.Home, colony.FloydOf(W1.WorktreePath));
    }

    [Fact]
    public void Alien_closed_matches_by_bug_id_across_worktrees()
    {
        events.Add(Reports.BugFound(new Bug("floyd-3")), W1);
        events.Add(Reports.AlienClosed("floyd-3"), W2);

        var colony = events.Project();

        Assert.Equal(AlienState.ClosedLost, Assert.Single(colony.Aliens).State);
        Assert.Equal(FloydState.Home, colony.FloydOf(W1.WorktreePath));
    }

    [Fact]
    public void Alien_closed_prefers_same_worktree_when_both_have_same_bug_id()
    {
        events.Add(Reports.BugFound(new Bug("floyd-3")), W1);
        events.Add(Reports.BugFound(new Bug("floyd-3")), W2);
        events.Add(Reports.AlienClosed("floyd-3"), W2);

        var aliens = events.Project().Aliens;

        Assert.Equal([(W1, AlienState.Open), (W2, AlienState.ClosedLost)], aliens.Select(a => (a.Worktree, a.State)));
    }

    [Fact]
    public void Alien_closed_with_unknown_id_records_a_warning_and_leaves_alien_open()
    {
        events.Add(Reports.BugFound(new Bug("floyd-3")), W1);
        var closeId = events.Add(Reports.AlienClosed("does-not-exist"), W1);

        var colony = events.Project();

        Assert.Equal(AlienState.Open, Assert.Single(colony.Aliens).State);
        var warning = Assert.Single(colony.Warnings);
        Assert.Contains("does-not-exist", warning, StringComparison.Ordinal);
        Assert.Contains(closeId.ToString(), warning, StringComparison.Ordinal);
        Assert.Contains("warnings", colony.ToJson().Select(p => p.Key));
    }

    [Fact]
    public void Alien_closed_matching_open_alien_records_no_warning()
    {
        events.Add(Reports.BugFound(new Bug("floyd-3")), W1);
        events.Add(Reports.AlienClosed("floyd-3"), W1);

        var colony = events.Project();

        Assert.Equal(AlienState.ClosedLost, Assert.Single(colony.Aliens).State);
        Assert.Empty(colony.Warnings);
        Assert.DoesNotContain("warnings", colony.ToJson().Select(p => p.Key));
    }

    [Fact]
    public void Alien_closed_does_not_close_wounded_alien_by_bug_id()
    {
        events.Add(Reports.BugFound(new Bug("floyd-3", Test: "N.C.Fail")), W1);
        events.Add(Reports.AgentResults(new Result("N.C.Fail", "red")), W1);
        events.Add(Reports.AlienClosed("floyd-3"), W1);

        var colony = events.Project();

        Assert.Equal(AlienState.Wounded, Assert.Single(colony.Aliens).State);
        Assert.Single(colony.Warnings);
    }

    [Fact]
    public void Alien_closed_prefers_internal_id_over_bug_id_in_same_worktree()
    {
        var report = events.Add(Reports.BugFound(new Bug("1-1"), new Bug("B2")), W1);
        events.Add(Reports.AlienClosed($"{report}-1"), W1);

        var aliens = events.Project().Aliens;

        Assert.Equal([($"{report}-0", AlienState.Open), ($"{report}-1", AlienState.ClosedLost)], aliens.Select(a => (a.Id, a.State)));
    }
}
