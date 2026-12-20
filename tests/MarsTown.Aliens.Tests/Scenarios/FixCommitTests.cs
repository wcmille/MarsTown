using MarsTown.Aliens.Tests.Harness;

namespace MarsTown.Aliens.Tests.Scenarios;

/// <summary>009 T061 (US6, FR-023): the commit on the green result that kills an alien becomes its fix commit.</summary>
public sealed class FixCommitTests
{
    private readonly EventScript events = new();

    [Fact]
    public void A_green_with_a_commit_on_a_wounded_alien_gives_a_dead_alien_with_that_fix_commit()
    {
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.A")));
        events.Add(Reports.AgentResults(new Result("N.C.A", "red")));
        events.Add(Reports.AgentResults(new Result("N.C.A", "green", Commit: "aaa1111")));

        var alien = Assert.Single(events.Project().Aliens);

        Assert.Equal((AlienState.Dead, "aaa1111"), (alien.State, alien.FixCommit));
    }

    [Fact]
    public void A_green_with_no_commit_leaves_no_fix_commit()
    {
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.A")));
        events.Add(Reports.AgentResults(new Result("N.C.A", "red")));
        events.Add(Reports.AgentResults(new Result("N.C.A", "green")));

        Assert.Null(Assert.Single(events.Project().Aliens).FixCommit);
    }

    [Fact]
    public void A_repeated_green_keeps_the_first_commit()
    {
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.A")));
        events.Add(Reports.AgentResults(new Result("N.C.A", "red")));
        events.Add(Reports.AgentResults(new Result("N.C.A", "green", Commit: "aaa1111")));
        events.Add(Reports.AgentResults(new Result("N.C.A", "green", Commit: "bbb2222")));

        var alien = Assert.Single(events.Project().Aliens);

        Assert.Equal((AlienState.Dead, "aaa1111"), (alien.State, alien.FixCommit));
    }

    [Fact]
    public void A_green_with_a_commit_kills_an_open_alien_that_never_had_a_red()
    {
        events.Add(Reports.Started());
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.A"), new Bug("B2", Test: "N.C.B")));
        events.Add(Reports.AgentResults(new Result("N.C.A", "green", Commit: "aaa1111"), new Result("N.C.B", "green", Commit: "bbb2222")));

        var colony = events.Project();

        Assert.Equal(
            [(AlienState.Dead, "aaa1111"), (AlienState.Dead, "bbb2222")],
            colony.Aliens.Select(a => (a.State, a.FixCommit!)));
        Assert.All(colony.Aliens, a => Assert.Equal([AlienState.Open, AlienState.Dead], a.History.Select(h => h.State)));
        Assert.Equal(FloydState.Home, colony.FloydOf(EventScript.W1.WorktreePath));
    }

    [Fact]
    public void A_green_with_no_commit_leaves_an_open_alien_open()
    {
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.A")));
        events.Add(Reports.AgentResults(new Result("N.C.A", "green")));
        events.Add(Reports.AgentResults(new Result("N.C.Other", "green", Bug: "B1")));

        var alien = Assert.Single(events.Project().Aliens);

        Assert.Equal((AlienState.Open, (string?)null), (alien.State, alien.FixCommit));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("B2")]
    public void A_green_of_an_unrelated_test_or_bug_leaves_an_open_alien_open(string? bug)
    {
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.A")));
        events.Add(Reports.AgentResults(new Result("N.C.Other", "green", Bug: bug, Commit: "aaa1111")));
        events.Add(Reports.AgentResults(new Result("N.C.A", "green", Commit: "bbb2222")), EventScript.W2);

        var alien = Assert.Single(events.Project().Aliens);

        Assert.Equal((AlienState.Open, (string?)null), (alien.State, alien.FixCommit));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_green_with_a_commit_kills_an_open_alien_by_bug_id(bool otherWorktree)
    {
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.Tentative")));
        events.Add(
            Reports.AgentResults(new Result("N.C.Actual", "green", Bug: "B1", Commit: "aaa1111")),
            otherWorktree ? EventScript.W2 : EventScript.W1);

        var alien = Assert.Single(events.Project().Aliens);

        Assert.Equal((AlienState.Dead, "aaa1111"), (alien.State, alien.FixCommit));
    }

    [Fact]
    public void A_failing_test_alien_gets_its_fix_commit_the_same_way()
    {
        events.Add(Reports.GameResults(1, new Result("N.C.Fail", "red")));
        events.Add(Reports.GameResults(2, new Result("N.C.Fail", "green", Commit: "ddd4444")));

        var alien = Assert.Single(events.Project().Aliens);

        Assert.Equal((AlienSource.FailingTest, AlienState.Dead, "ddd4444"), (alien.Source, alien.State, alien.FixCommit));
    }

    [Fact]
    public void A_later_green_with_a_commit_gives_a_dead_alien_with_no_commit_its_fix_and_changes_nothing_else()
    {
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.A")));
        events.Add(Reports.AgentResults(new Result("N.C.A", "red")));
        events.Add(Reports.AgentResults(new Result("N.C.A", "green")));
        var before = Assert.Single(events.Project().Aliens);

        events.Add(Reports.AgentResults(new Result("N.C.A", "green", Commit: "aaa1111")));
        var after = Assert.Single(events.Project().Aliens);

        Assert.Equal((AlienState.Dead, "aaa1111"), (after.State, after.FixCommit));
        Assert.Equal(before.History, after.History);
    }

    [Fact]
    public void A_later_green_does_not_overwrite_a_fix_commit_and_one_with_no_commit_changes_nothing()
    {
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.A")));
        events.Add(Reports.AgentResults(new Result("N.C.A", "red")));
        events.Add(Reports.AgentResults(new Result("N.C.A", "green")));
        events.Add(Reports.AgentResults(new Result("N.C.A", "green")));
        events.Add(Reports.AgentResults(new Result("N.C.A", "green", Commit: "aaa1111")));
        events.Add(Reports.AgentResults(new Result("N.C.A", "green", Commit: "bbb2222")));

        var alien = Assert.Single(events.Project().Aliens);

        Assert.Equal((AlienState.Dead, "aaa1111", 3), (alien.State, alien.FixCommit, alien.History.Count));
    }

    [Fact]
    public void A_later_green_with_a_commit_goes_to_the_most_recent_alien_of_the_test_only_when_it_is_dead()
    {
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.A"), new Bug("L1", Test: "N.C.L")));
        events.Add(Reports.AgentResults(new Result("N.C.A", "red")));
        events.Add(Reports.AgentResults(new Result("N.C.A", "green")));
        events.Add(Reports.AgentResults(new Result("N.C.A", "red")));
        events.Add(Reports.AgentResults(new Result("N.C.A", "green")));
        events.Add(Reports.AlienClosed(events.Project().Aliens.Single(a => a.BugId == "L1").Id));
        events.Add(Reports.AgentResults(
            new Result("N.C.A", "green", Commit: "aaa1111"),
            new Result("N.C.L", "green", Commit: "ccc3333"),
            new Result("N.C.None", "green", Commit: "ddd4444")));

        var aliens = events.Project().Aliens;

        Assert.Equal(
            [("N.C.A", AlienState.Dead, (string?)null), ("N.C.L", AlienState.ClosedLost, null), ("N.C.A", AlienState.Dead, "aaa1111")],
            aliens.Select(a => (a.Test!, a.State, a.FixCommit)));
    }

    [Fact]
    public void A_green_with_a_commit_that_came_before_the_bug_report_settles_its_alien()
    {
        events.Add(Reports.Started());
        events.Add(Reports.AgentResults(new Result("N.C.A", "green", Commit: "aaa1111"), new Result("N.C.B", "green", Commit: "bbb2222")));
        var report = events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.A"), new Bug("B2", Test: "N.C.B"), new Bug("B3", Test: "N.C.A")));

        var colony = events.Project();

        Assert.Equal(
            [("N.C.A", AlienState.Dead, "aaa1111"), ("N.C.B", AlienState.Dead, "bbb2222")],
            colony.Aliens.Select(a => (a.Test!, a.State, a.FixCommit!)));
        Assert.All(colony.Aliens, a => Assert.Equal(
            [(AlienState.Open, report), (AlienState.Dead, report)],
            a.History.Select(h => (h.State, h.EventId))));
        Assert.Equal(FloydState.Home, colony.FloydOf(EventScript.W1.WorktreePath));
    }

    [Theory]
    [InlineData("N.C.A", null, false)]
    [InlineData("N.C.Other", "aaa1111", false)]
    [InlineData("N.C.A", "aaa1111", true)]
    public void An_earlier_green_with_no_commit_or_of_another_test_or_worktree_settles_nothing(string test, string? commit, bool otherWorktree)
    {
        events.Add(Reports.AgentResults(new Result(test, "green", Commit: commit)), otherWorktree ? EventScript.W2 : EventScript.W1);
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.A")));

        var alien = Assert.Single(events.Project().Aliens);

        Assert.Equal((AlienState.Open, (string?)null), (alien.State, alien.FixCommit));
    }

    [Fact]
    public void An_earlier_green_settles_only_the_first_bug_report_of_its_test()
    {
        events.Add(Reports.AgentResults(new Result("N.C.A", "green", Commit: "aaa1111")));
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.A")));
        events.Add(Reports.BugFound(new Bug("B2", Test: "N.C.A")));

        var aliens = events.Project().Aliens;

        Assert.Equal([AlienState.Dead, AlienState.Open], aliens.Select(a => a.State));
    }

    [Fact]
    public void A_green_used_on_an_alien_settles_no_later_bug_of_the_same_test()
    {
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.A")));
        events.Add(Reports.AgentResults(new Result("N.C.A", "green", Commit: "aaa1111")));
        events.Add(Reports.AgentResults(new Result("N.C.A", "green", Commit: "bbb2222")));
        events.Add(Reports.BugFound(new Bug("B2", Test: "N.C.A")));

        var aliens = events.Project().Aliens;

        Assert.Equal([AlienState.Dead, AlienState.Open], aliens.Select(a => a.State));
    }

    [Fact]
    public void A_red_after_an_earlier_green_voids_that_green()
    {
        events.Add(Reports.AgentResults(new Result("N.C.A", "green", Commit: "aaa1111")));
        events.Add(Reports.AgentResults(new Result("N.C.A", "red")));
        events.Add(Reports.AgentResults(new Result("N.C.A", "green")));
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.A")));

        var aliens = events.Project().Aliens;

        Assert.Equal([AlienState.Dead, AlienState.Open], aliens.Select(a => a.State));
    }

    [Fact]
    public void ToJson_writes_fix_commit_and_null_when_absent()
    {
        events.Add(Reports.BugFound(new Bug("B1", Test: "N.C.A"), new Bug("B2")));
        events.Add(Reports.AgentResults(new Result("N.C.A", "red")));
        events.Add(Reports.AgentResults(new Result("N.C.A", "green", Commit: "aaa1111")));

        var aliens = events.Project().ToJson()["aliens"]!.AsArray();

        Assert.Equal("aaa1111", aliens[0]!["fix_commit"]!.GetValue<string>());
        Assert.True(aliens[1]!.AsObject().ContainsKey("fix_commit"));
        Assert.Null(aliens[1]!["fix_commit"]);
    }
}
