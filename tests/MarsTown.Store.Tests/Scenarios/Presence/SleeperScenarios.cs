using System.Text.Json.Nodes;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>
/// Spec 005 US7, FR-020 as amended 2026-12-16 (developer: "if at least one Hodor is awake, no Hodors should be
/// sleeping"): while a worktree of an agent is awake (working, walking or waiting), the agent's other worktrees that
/// went home have no row. With no worktree awake the agent has the one unlabelled sleeping row (tasks T055, T056).
/// Expiry 30 minutes, walk 10 seconds; the clock starts at 10:00.
/// </summary>
public sealed class SleeperScenarios
{
    private const string F004 = PresenceScenario.Feature004;
    private static readonly TimeSpan Walk = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan OneSecond = TimeSpan.FromSeconds(1);

    /// <summary>Hodor starts on 004 in every worktree at 10:00.</summary>
    private static PresenceScenario HodorIn(params string[] worktrees)
    {
        var s = new PresenceScenario(worktrees) { Agents = new(FakeAgentDirectory.Hodor) };
        foreach (var worktree in worktrees)
        {
            s.Report(worktree, "Hodor", feature: F004);
        }

        return s;
    }

    /// <summary>Advances the clock by <paramref name="time"/> while <paramref name="worktree"/> reports every 20 minutes, so it stays awake.</summary>
    private static void AdvanceKeepingAwake(PresenceScenario s, string worktree, TimeSpan time)
    {
        var step = TimeSpan.FromMinutes(20);
        while (time > step)
        {
            s.Clock.Advance(step);
            time -= step;
            s.Report(worktree, "Hodor", kind: "progress", feature: F004);
        }

        s.Clock.Advance(time);
    }

    private static JsonArray Rows(PresenceScenario s, string agent = "Hodor") =>
        [.. s.Snapshot()["rows"]!.AsArray().Where(r => (string?)r!["agent"] == agent).Select(r => r!.DeepClone())];

    private static List<(string? Branch, string State)> States(PresenceScenario s, string agent = "Hodor") =>
        [.. Rows(s, agent).Select(r => ((string?)r!["branch"], (string)r["state"]!))];

    [Fact]
    public void US7_5a_a_worktree_that_walked_home_has_no_row_while_its_sibling_works()
    {
        using var s = HodorIn("W1", "W2");
        s.Clock.Advance(TimeSpan.FromMinutes(5));
        s.Report("W1", "Hodor", kind: "done", feature: F004);
        s.Clock.Advance(Walk);

        Assert.Equal([("b2", "working")], States(s));

        AdvanceKeepingAwake(s, "W2", TimeSpan.FromHours(2));
        Assert.Equal([("b2", "working")], States(s));
    }

    [Fact]
    public void US7_5b_a_sibling_waiting_for_a_decision_also_gives_the_worktree_that_went_home_no_row()
    {
        using var s = HodorIn("W1", "W2");
        s.Clock.Advance(TimeSpan.FromMinutes(4));
        s.Report("W2", "Hodor", kind: "question", feature: F004, message: "Which layout?");
        s.Clock.Advance(TimeSpan.FromMinutes(1));
        s.Report("W1", "Hodor", kind: "done", feature: F004);
        s.Clock.Advance(Walk);

        Assert.Equal([("b2", "waiting_for_decision")], States(s));
    }

    [Fact]
    public void US7_5b_a_sibling_walking_to_a_place_also_gives_the_worktree_that_went_home_no_row()
    {
        using var s = new PresenceScenario("W1", "W2") { Agents = new(FakeAgentDirectory.Hodor) };
        s.Report("W1", "Hodor", feature: F004);
        s.Clock.Advance(TimeSpan.FromMinutes(5));
        s.Report("W1", "Hodor", kind: "done", feature: F004);
        s.Clock.Advance(TimeSpan.FromMinutes(5));
        s.Report("W2", "Hodor", feature: F004);
        s.Clock.Advance(TimeSpan.FromSeconds(5));

        var row = Assert.Single(Rows(s));
        Assert.Equal(("b2", "walking", "house:Hodor"), ((string?)row!["branch"], (string?)row["state"], (string?)row["walk"]!["from"]));
    }

    [Fact]
    public void US7_5c_with_both_worktrees_home_the_agent_has_one_unlabelled_sleeping_row_since_the_later_walk_end()
    {
        using var s = HodorIn("W1", "W2");
        s.Clock.Advance(TimeSpan.FromMinutes(5));
        s.Report("W1", "Hodor", kind: "done", feature: F004);
        s.Clock.Advance(TimeSpan.FromMinutes(1));
        s.Report("W2", "Hodor", kind: "done", feature: F004);
        s.Clock.Advance(Walk);

        var row = Assert.Single(Rows(s));
        Assert.Equal(
            ("sleeping", null, "Hodor", "2026-12-16T10:06:10.000Z"),
            ((string?)row!["state"], (string?)row["worktree_path"], (string?)row["label"], (string?)row["since"]));
    }

    [Fact]
    public void US7_5d_a_silent_worktree_has_no_row_from_expiry_plus_walk_while_a_sibling_is_awake()
    {
        using var s = HodorIn("W1", "W2");
        AdvanceKeepingAwake(s, "W2", TimeSpan.FromMinutes(30) + Walk - OneSecond);
        Assert.Equal([("b1", "walking"), ("b2", "working")], States(s));

        s.Clock.Advance(OneSecond);
        Assert.Equal([("b2", "working")], States(s));
    }

    [Fact]
    public void US7_5e_of_three_worktrees_only_the_awake_one_has_a_row()
    {
        using var s = HodorIn("W3", "W1", "W2");
        s.Clock.Advance(TimeSpan.FromMinutes(5));
        s.Report("W2", "Hodor", kind: "done", feature: F004);
        s.Report("W1", "Hodor", kind: "done", feature: F004);
        s.Clock.Advance(Walk);

        var row = Assert.Single(Rows(s));
        Assert.Equal((s.PathOf("W3"), "working"), ((string?)row!["worktree_path"], (string?)row["state"]));
    }

    [Fact]
    public void US7_5f_reports_older_than_twice_the_expiry_plus_the_walk_are_never_read()
    {
        using var s = HodorIn("W1");
        for (var i = 0; i < 4; i++)
        {
            s.Clock.Advance(TimeSpan.FromMinutes(25));
            s.Report("W1", "Hodor", kind: "progress", feature: F004);
        }

        s.Clock.Advance(TimeSpan.FromMinutes(20));

        // Now 12:00; reports from 10:59:50 on are read (60 minutes + 0:10 before now), so the stint is known from
        // 11:15 and the reports of 10:00 to 10:50 are never read.
        Assert.Equal("2026-12-16T11:15:00.000Z", (string?)s.Row("Hodor")["since"]);
    }

    [Fact]
    public void US7_5h_a_single_worktree_that_went_home_sleeps_in_the_one_unlabelled_row()
    {
        using var s = HodorIn("W1");
        s.Clock.Advance(TimeSpan.FromMinutes(5));
        s.Report("W1", "Hodor", kind: "done", feature: F004);
        s.Clock.Advance(Walk);

        var row = Assert.Single(Rows(s));
        Assert.Equal(
            ("sleeping", null, "Hodor", "2026-12-16T10:05:10.000Z"),
            ((string?)row!["state"], (string?)row["worktree_path"], (string?)row["label"], (string?)row["since"]));
    }

    [Fact]
    public void US7_5i_the_worktree_that_sent_done_walks_home_beside_its_working_sibling_and_then_has_no_row()
    {
        using var s = HodorIn("W1", "W2");
        s.Clock.Advance(TimeSpan.FromMinutes(5));
        s.Report("W1", "Hodor", kind: "done", feature: F004);
        s.Clock.Advance(OneSecond);

        var rows = Rows(s);
        Assert.Equal([("b1", "walking"), ("b2", "working")], rows.Select(r => ((string?)r!["branch"], (string)r["state"]!)));
        Assert.Equal(("house:Hodor", "done"), ((string?)rows[0]!["walk"]!["to"], (string?)rows[0]!["walk"]!["reason"]));

        s.Clock.Advance(Walk - OneSecond - OneSecond);
        Assert.Equal([("b1", "walking"), ("b2", "working")], States(s));

        s.Clock.Advance(OneSecond);
        Assert.Equal([("b2", "working")], States(s));
        Assert.DoesNotContain(Rows(s), r => (string?)r!["state"] == "sleeping");
    }

    [Fact]
    public void US7_6_Picard_never_has_a_sleeping_row_even_with_reports_from_two_worktrees()
    {
        using var s = new PresenceScenario("W1", "W2") { Agents = new(FakeAgentDirectory.Picard) };
        s.Report("W1", "Picard");
        s.Report("W2", "Picard");
        s.Clock.Advance(TimeSpan.FromMinutes(5));
        s.Report("W1", "Picard", kind: "done");
        s.Clock.Advance(Walk);

        var rows = Rows(s, "Picard");
        Assert.NotEmpty(rows);
        Assert.All(rows, r => Assert.Equal(("working", "colony-center"), ((string?)r!["state"], (string?)r["place"])));
    }
}
