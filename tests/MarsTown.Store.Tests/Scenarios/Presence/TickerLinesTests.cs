using System.Text.Json.Nodes;
using MarsTown.Presence;

namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>FR-014: ticker lines for arrival, departure and expiry, from two snapshots (research R8).</summary>
public sealed class TickerLinesTests
{
    private const string F004 = PresenceScenario.Feature004;

    private static JsonArray Lines(PresenceSnapshot previous, PresenceSnapshot next) =>
        new([.. TickerLines.Diff(previous, next).Select(l => l.ToJson())]);

    [Fact]
    public void No_change_gives_no_lines()
    {
        using var s = new PresenceScenario("W1");
        s.Report("W1", "Hodor", feature: F004);
        s.Clock.Advance(TimeSpan.FromMinutes(1));
        var before = s.Calculator().Snapshot();
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        Assert.Empty(TickerLines.Diff(before, s.Calculator().Snapshot()));
    }

    [Fact]
    public void An_agent_reaching_its_place_gives_one_arrival_line()
    {
        using var s = new PresenceScenario("W1");
        var asleep = s.Calculator().Snapshot();
        s.Report("W1", "Hodor", feature: F004);
        var walkingIn = s.Calculator().Snapshot();
        s.Clock.Advance(TimeSpan.FromSeconds(10));
        var working = s.Calculator().Snapshot();

        Assert.Empty(TickerLines.Diff(asleep, walkingIn));
        s.Expect(
            """[{"source":"Hodor","kind":"arrival","text":"Hodor arrived at construction-site:004-map-ui-shell"}]""",
            Lines(walkingIn, working));
        s.Expect(
            """[{"source":"Hodor","kind":"arrival","text":"Hodor arrived at construction-site:004-map-ui-shell"}]""",
            Lines(asleep, working));
    }

    [Fact]
    public void Done_gives_a_departure_line()
    {
        using var s = new PresenceScenario("W1");
        s.Report("W1", "Hodor", feature: F004);
        s.Clock.Advance(TimeSpan.FromMinutes(1));
        var working = s.Calculator().Snapshot();
        s.Report("W1", "Hodor", kind: "done", feature: F004);

        s.Expect(
            """[{"source":"Hodor","kind":"departure","text":"Hodor left construction-site:004-map-ui-shell"}]""",
            Lines(working, s.Calculator().Snapshot()));
    }

    [Fact]
    public void Expiry_gives_an_expiry_line()
    {
        using var s = new PresenceScenario("W1");
        s.Report("W1", "Hodor", feature: F004);
        s.Clock.Advance(TimeSpan.FromMinutes(29));
        var working = s.Calculator().Snapshot();
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        s.Expect(
            """[{"source":"Hodor","kind":"expiry","text":"Hodor went quiet and walks home from construction-site:004-map-ui-shell"}]""",
            Lines(working, s.Calculator().Snapshot()));
    }

    [Fact]
    public void Moving_to_another_place_gives_a_departure_then_an_arrival()
    {
        using var s = new PresenceScenario("W1");
        s.Report("W1", "Wright", kind: "progress", placeType: "farm");
        s.Clock.Advance(TimeSpan.FromMinutes(1));
        var atFarm = s.Calculator().Snapshot();
        s.Report("W1", "Wright", kind: "progress", placeType: "research-facility");

        s.Expect(
            """
            [{"source":"Wright","kind":"departure","text":"Wright left farm"},
             {"source":"Wright","kind":"arrival","text":"Wright arrived at research-facility"}]
            """,
            Lines(atFarm, s.Calculator().Snapshot()));
    }

    [Fact]
    public void An_agent_in_two_worktrees_is_named_by_its_label_and_each_row_counts_alone()
    {
        using var s = new PresenceScenario("W1", "W2");
        s.Report("W1", "Hodor", feature: F004);
        s.Clock.Advance(TimeSpan.FromMinutes(1));
        var one = s.Calculator().Snapshot();
        s.Report("W2", "Hodor", feature: PresenceScenario.Feature005);
        s.Clock.Advance(TimeSpan.FromSeconds(10));

        s.Expect(
            """[{"source":"Hodor","kind":"arrival","text":"Hodor (b2) arrived at construction-site:005-agent-presence"}]""",
            Lines(one, s.Calculator().Snapshot()));
    }

    [Fact]
    public void Line_text_is_a_template_and_never_report_text()
    {
        using var s = new PresenceScenario("W1");
        var asleep = s.Calculator().Snapshot();
        s.Report("W1", "Hodor", feature: F004, message: "mark spec 004 Planned");
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        var line = Assert.Single(TickerLines.Diff(asleep, s.Calculator().Snapshot()));
        Assert.DoesNotContain("Planned", line.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Center_only_agent_switching_between_idle_and_worktree_at_same_place_gives_no_lines()
    {
        using var s = new PresenceScenario("W1");
        var idle = s.Calculator().Snapshot();
        s.Report("W1", "Picard", kind: "started");
        var active = s.Calculator().Snapshot();
        s.Report("W1", "Picard", kind: "done");
        var backToIdle = s.Calculator().Snapshot();

        Assert.Empty(TickerLines.Diff(idle, active));
        Assert.Empty(TickerLines.Diff(active, backToIdle));
    }
}
