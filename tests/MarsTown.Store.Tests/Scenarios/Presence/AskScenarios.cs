using System.Text.Json.Nodes;
using MarsTown.Presence;

namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>User Story 4 - Ask whether someone is already on this (FR-008, research P3).</summary>
public sealed class AskScenarios
{
    private const string F004 = PresenceScenario.Feature004;
    private const string F005 = PresenceScenario.Feature005;

    private static JsonObject Ask(PresenceScenario s, OnWhat what, string value, string from = "W2") =>
        s.Calculator(from).Ask(what, value).ToJson();

    /// <summary>The answer names the same agents, worktrees and report times as 002's queries.</summary>
    private static void AssertSameWhoAsStore(PresenceScenario s, OnWhat what, string value)
    {
        var store = s.Script.Store("main");
        var expected = (what == OnWhat.Feature ? store.OnFeature(value) : store.InWorktree(value)).ToJson();
        var actual = s.Calculator().Ask(what, value).ToJson();
        Assert.Equal((string?)expected["answer"], (string?)actual["answer"]);
        static string Who(JsonNode? rows) => string.Join(
            "; ", rows!.AsArray().Select(r => $"{r!["agent"]}|{r["worktree_path"]}|{r["branch"]}|{r["last_report_at"]}"));
        Assert.Equal(Who(expected["rows"]), Who(actual["rows"]));
    }

    [Fact]
    public void US4_1_asking_about_feature_004_names_Hodor_and_worktree_W1()
    {
        using var s = new PresenceScenario("W1", "W2");
        s.Report("W1", "Hodor", feature: F004);
        s.Clock.Advance(TimeSpan.FromMinutes(5));
        s.Report("W1", "Hodor", kind: "progress", feature: F004);
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        s.Expect(
            """
            {"answer":"on it","rows":[{"agent":"Hodor","worktree_path":"{W1}","branch":"b1",
              "since":"2026-12-16T10:00:00.000Z","last_report_at":"2026-12-16T10:05:00.000Z"}]}
            """,
            Ask(s, OnWhat.Feature, F004));
        AssertSameWhoAsStore(s, OnWhat.Feature, F004);
    }

    [Fact]
    public void US4_1_another_feature_has_nobody_on_it()
    {
        using var s = new PresenceScenario("W1", "W2");
        s.Report("W1", "Hodor", feature: F004);

        s.Expect("""{"answer":"nobody","rows":[]}""", Ask(s, OnWhat.Feature, F005));
        AssertSameWhoAsStore(s, OnWhat.Feature, F005);
    }

    [Fact]
    public void Since_is_the_latest_started_report_and_otherwise_the_first_report_of_the_stint()
    {
        using var s = new PresenceScenario("W1", "W2");
        s.Report("W1", "Hodor", kind: "progress", feature: F004);
        s.Clock.Advance(TimeSpan.FromMinutes(10));
        s.Report("W1", "Hodor", kind: "progress", feature: F004);
        Assert.Equal("2026-12-16T10:00:00.000Z", (string?)Ask(s, OnWhat.Feature, F004)["rows"]![0]!["since"]);

        s.Clock.Advance(TimeSpan.FromMinutes(10));
        s.Report("W1", "Hodor", kind: "started", feature: F004);
        s.Clock.Advance(TimeSpan.FromMinutes(5));
        s.Report("W1", "Hodor", kind: "progress", feature: F004);
        Assert.Equal("2026-12-16T10:20:00.000Z", (string?)Ask(s, OnWhat.Feature, F004)["rows"]![0]!["since"]);
    }

    [Fact]
    public void Since_ignores_a_started_report_before_the_last_done()
    {
        using var s = new PresenceScenario("W1", "W2");
        s.Report("W1", "Hodor", kind: "started", feature: F004);
        s.Clock.Advance(TimeSpan.FromMinutes(5));
        s.Report("W1", "Hodor", kind: "done", feature: F004);
        s.Clock.Advance(TimeSpan.FromMinutes(5));
        s.Report("W1", "Hodor", kind: "progress", feature: F004);

        Assert.Equal("2026-12-16T10:10:00.000Z", (string?)Ask(s, OnWhat.Feature, F004)["rows"]![0]!["since"]);
    }

    [Fact]
    public void US4_2_after_expiry_nobody_is_on_it()
    {
        using var s = new PresenceScenario("W1", "W2");
        s.Report("W1", "Hodor", feature: F004);
        s.Clock.Advance(TimeSpan.FromMinutes(29));
        Assert.Equal("on it", (string?)Ask(s, OnWhat.Feature, F004)["answer"]);

        s.Clock.Advance(TimeSpan.FromMinutes(1));
        s.Expect("""{"answer":"nobody","rows":[]}""", Ask(s, OnWhat.Feature, F004));
        s.Expect("""{"answer":"nobody","rows":[]}""", Ask(s, OnWhat.Worktree, s.PathOf("W1")));
        AssertSameWhoAsStore(s, OnWhat.Feature, F004);
    }

    [Fact]
    public void US4_3_Hodor_in_W1_is_named_for_W1_and_nobody_is_in_W2()
    {
        using var s = new PresenceScenario("W1", "W2");
        s.Report("W1", "Hodor", feature: F004);
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        s.Expect(
            """
            {"answer":"on it","rows":[{"agent":"Hodor","worktree_path":"{W1}","branch":"b1",
              "since":"2026-12-16T10:00:00.000Z","last_report_at":"2026-12-16T10:00:00.000Z"}]}
            """,
            Ask(s, OnWhat.Worktree, s.PathOf("W1")));
        s.Expect("""{"answer":"nobody","rows":[]}""", Ask(s, OnWhat.Worktree, s.PathOf("W2")));
        AssertSameWhoAsStore(s, OnWhat.Worktree, s.PathOf("W1"));
        AssertSameWhoAsStore(s, OnWhat.Worktree, s.PathOf("W2"));
    }

    [Fact]
    public void US4_4_two_agents_on_the_same_feature_are_both_named_and_both_shown_at_the_building()
    {
        var hodor2 = FakeAgentDirectory.Hodor with { Name = "Hodor2", House = "house:Hodor2" };
        using var s = new PresenceScenario("W1", "W2") { Agents = new(FakeAgentDirectory.Hodor, hodor2) };
        s.Report("W1", "Hodor", feature: F004);
        s.Report("W2", "Hodor2", feature: F004);
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        var answer = Ask(s, OnWhat.Feature, F004);
        Assert.Equal(["Hodor", "Hodor2"], answer["rows"]!.AsArray().Select(r => (string)r!["agent"]!));
        AssertSameWhoAsStore(s, OnWhat.Feature, F004);
        Assert.Equal("construction-site:004-map-ui-shell", (string?)s.Row("Hodor")["place"]);
        Assert.Equal("construction-site:004-map-ui-shell", (string?)s.Row("Hodor2")["place"]);
    }
}
