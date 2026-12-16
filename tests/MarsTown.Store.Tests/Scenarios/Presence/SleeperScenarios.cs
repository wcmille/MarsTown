using System.Text.Json.Nodes;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>
/// Spec 005 US7, FR-020 (decision D2): while a worktree of an agent is awake or walking, each other worktree whose
/// walk home ended less than <c>sleep_minutes</c> (default 60) ago keeps a sleeping row, so a figure that walks home
/// does not vanish. With no worktree awake the agent has the one unlabelled sleeping row as before (task T036).
/// Expiry 30 minutes, walk 10 seconds; the clock starts at 10:00.
/// </summary>
public sealed class SleeperScenarios
{
    private const string F004 = PresenceScenario.Feature004;
    private static readonly TimeSpan Walk = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(60);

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
    public void US7_5a_a_worktree_that_walked_home_keeps_a_labelled_sleeping_row_while_its_sibling_works()
    {
        using var s = HodorIn("W1", "W2");
        s.Clock.Advance(TimeSpan.FromMinutes(5));
        s.Report("W1", "Hodor", kind: "done", feature: F004);
        s.Clock.Advance(Walk);

        var rows = Rows(s);
        Assert.Equal(2, rows.Count);
        s.Expect(
            """
            {"agent":"Hodor","worktree_path":"{W1}","branch":"b1","state":"sleeping","animation":"sleeping","place":null,"at_house":true,"inside_building":false,
             "walk":null,"since":"2026-12-16T10:05:10.000Z","live":false,"note":null,"label":"Hodor (b1)"}
            """,
            rows[0]);
        Assert.Equal(("b2", "working", "Hodor (b2)"), ((string?)rows[1]!["branch"], (string?)rows[1]!["state"], (string?)rows[1]!["label"]));
    }

    [Fact]
    public void US7_5b_the_sleeping_row_is_kept_until_the_window_after_the_walk_ended_and_is_gone_at_it()
    {
        using var s = HodorIn("W1", "W2");
        s.Clock.Advance(TimeSpan.FromMinutes(5));
        s.Report("W1", "Hodor", kind: "done", feature: F004);
        AdvanceKeepingAwake(s, "W2", Walk + Window - TimeSpan.FromSeconds(1));

        Assert.Equal([("b1", "sleeping"), ("b2", "working")], States(s));

        s.Clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal([("b2", "working")], States(s));
    }

    [Fact]
    public void US7_5c_with_no_worktree_awake_the_agent_has_one_unlabelled_sleeping_row_whatever_the_window()
    {
        using var s = HodorIn("W1", "W2");
        s.Clock.Advance(TimeSpan.FromMinutes(5));
        s.Report("W1", "Hodor", kind: "done", feature: F004);
        s.Clock.Advance(TimeSpan.FromMinutes(1));
        s.Report("W2", "Hodor", kind: "done", feature: F004);
        s.Clock.Advance(Walk);

        var row = Assert.Single(Rows(s));
        Assert.Equal(("sleeping", null, "Hodor"), ((string?)row!["state"], (string?)row["worktree_path"], (string?)row["label"]));
    }

    [Fact]
    public void US7_5d_a_silent_worktree_sleeps_from_expiry_plus_walk_and_is_kept_for_the_window_while_a_sibling_is_awake()
    {
        using var s = HodorIn("W1", "W2");
        AdvanceKeepingAwake(s, "W2", TimeSpan.FromMinutes(30) + Walk);

        var sleeper = Rows(s)[0]!;
        Assert.Equal(("b1", "sleeping", "2026-12-16T10:30:10.000Z"), ((string?)sleeper["branch"], (string?)sleeper["state"], (string?)sleeper["since"]));

        AdvanceKeepingAwake(s, "W2", Window - TimeSpan.FromSeconds(1));
        Assert.Equal([("b1", "sleeping"), ("b2", "working")], States(s));
        s.Clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal([("b2", "working")], States(s));
    }

    [Fact]
    public void US7_5e_three_worktrees_give_rows_in_path_order_each_labelled_by_branch()
    {
        using var s = HodorIn("W3", "W1", "W2");
        s.Clock.Advance(TimeSpan.FromMinutes(5));
        s.Report("W2", "Hodor", kind: "done", feature: F004);
        s.Report("W1", "Hodor", kind: "done", feature: F004);
        s.Clock.Advance(Walk);

        var rows = Rows(s);
        Assert.Equal(new[] { "W1", "W2", "W3" }.Select(s.PathOf).Order(StringComparer.Ordinal), rows.Select(r => (string)r!["worktree_path"]!));
        Assert.Equal(["Hodor (b1)", "Hodor (b2)", "Hodor (b3)"], rows.Select(r => (string)r!["label"]!));
        Assert.Equal(["sleeping", "sleeping", "working"], rows.Select(r => (string)r!["state"]!));
    }

    [Fact]
    public void US7_5f_the_read_window_is_twice_the_expiry_plus_the_walk_plus_the_sleeper_window()
    {
        using var s = HodorIn("W1");
        using (var db = s.Script.OpenDatabase())
        {
            DirectSql.Execute(db, "INSERT INTO settings (key, value) VALUES ('sleep_minutes', '15');");
        }

        for (var i = 0; i < 4; i++)
        {
            s.Clock.Advance(TimeSpan.FromMinutes(25));
            s.Report("W1", "Hodor", kind: "progress", feature: F004);
        }

        s.Clock.Advance(TimeSpan.FromMinutes(20));

        // Now 12:00; reports from 10:44:50 on are read (60 + 0:10 + 15 minutes before now), so the stint is known from 10:50
        // and the 10:25 report is never read.
        Assert.Equal("2026-12-16T10:50:00.000Z", (string?)s.Row("Hodor")["since"]);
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
