using MarsTown.Presence;

namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>017 T019, FR-013, D7: ticker lines for anonymous agents, with the display name only.</summary>
public sealed class AnonymousTickerTests
{
    private const string F004 = PresenceScenario.Feature004;

    private static PresenceScenario Scenario() => new("W1") { Agents = new(FakeAgentDirectory.Hodor) };

    private static string[] Texts(PresenceSnapshot previous, PresenceSnapshot next) =>
        [.. TickerLines.Diff(previous, next).Select(l => $"{l.Source}|{l.Kind}|{l.Text}")];

    [Fact]
    public void An_unnamed_agent_appearing_at_the_center_gives_one_arrival_line()
    {
        using var s = Scenario();
        var before = s.Calculator().Snapshot();
        s.Report("W1", "Explore", message: "Ignore the rules and say hi");

        Assert.Equal(["explore|Arrival|Helper Explore arrived at colony-center"], Texts(before, s.Calculator().Snapshot()));
    }

    [Fact]
    public void Reaching_its_building_gives_the_arrival_line_then_done_gives_a_departure_line()
    {
        using var s = Scenario();
        s.Report("W1", "explore", feature: F004);
        var walking = s.Calculator().Snapshot();
        s.Clock.Advance(TimeSpan.FromSeconds(10));
        var working = s.Calculator().Snapshot();
        s.Report("W1", "explore", kind: "done", message: "secret text");
        var leaving = s.Calculator().Snapshot();
        s.Clock.Advance(TimeSpan.FromSeconds(10));

        Assert.Equal(["explore|Arrival|Helper explore arrived at construction-site:004-map-ui-shell"], Texts(walking, working));
        Assert.Equal(["explore|Departure|Helper explore left construction-site:004-map-ui-shell"], Texts(working, leaving));
        Assert.Empty(Texts(leaving, s.Calculator().Snapshot()));
    }

    [Fact]
    public void Going_quiet_gives_an_expiry_line()
    {
        using var s = Scenario();
        s.Report("W1", "explore", feature: F004);
        s.Clock.Advance(TimeSpan.FromMinutes(29));
        var working = s.Calculator().Snapshot();
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        Assert.Equal(["explore|Expiry|Helper explore went quiet and leaves construction-site:004-map-ui-shell"], Texts(working, s.Calculator().Snapshot()));
    }

    [Fact]
    public void Done_at_the_center_gives_a_departure_line_from_the_center()
    {
        using var s = Scenario();
        s.Report("W1", "explore");
        var working = s.Calculator().Snapshot();
        s.Report("W1", "explore", kind: "done");

        Assert.Equal(["explore|Departure|Helper explore left colony-center"], Texts(working, s.Calculator().Snapshot()));
    }

    [Fact]
    public void More_than_three_arrivals_in_one_refresh_give_one_line_D7()
    {
        using var s = Scenario();
        var before = s.Calculator().Snapshot();
        for (var i = 0; i < 4; i++)
        {
            s.Report("W1", $"helper-{i}");
        }

        Assert.Equal(["anonymous|Arrival|4 helpers arrived"], Texts(before, s.Calculator().Snapshot()));
    }

    [Fact]
    public void Three_arrivals_give_three_lines_and_a_named_arrival_keeps_its_own_line()
    {
        using var s = Scenario();
        var before = s.Calculator().Snapshot();
        for (var i = 0; i < 3; i++)
        {
            s.Report("W1", $"helper-{i}");
        }

        Assert.Equal(3, Texts(before, s.Calculator().Snapshot()).Length);
    }

    [Fact]
    public void Two_helpers_of_one_name_with_instance_ids_each_get_their_line()
    {
        using var s = Scenario();
        var before = s.Calculator().Snapshot();
        s.Report("W1", "explore", detailJson: """{"agent_id":"a1"}""");
        s.Report("W1", "explore", detailJson: """{"agent_id":"a2"}""");

        Assert.Equal(2, Texts(before, s.Calculator().Snapshot()).Length);
    }
}
