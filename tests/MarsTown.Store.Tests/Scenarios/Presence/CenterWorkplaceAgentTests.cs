using System.Text.Json.Nodes;
using MarsTown.Presence;

namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>
/// 005 FR-006 (amended 2026-12-22): only Picard, by name, is always at the colony center. An agent whose
/// Workplace is the colony center (Newton: "an agent without a workplace uses the command center") walks and sleeps.
/// </summary>
public sealed class CenterWorkplaceAgentTests
{
    private static JsonNode Newton(PresenceScenario s) =>
        Assert.Single(
            new PresenceCalculator(s.Script.Store("main"), new FakeAgentDirectory(FakeAgentDirectory.Newton), s.Places, s.Clock)
                .Snapshot().ToJson()["rows"]!.AsArray(),
            r => (string?)r!["agent"] == "Newton")!;

    private static (string?, string?, bool, bool?) Summary(JsonNode row) =>
        ((string?)row["state"], (string?)row["place"], (bool)row["at_house"]!, (bool?)row["live"]);

    [Fact]
    public void A_live_report_puts_Newton_working_at_the_colony_center()
    {
        using var s = new PresenceScenario("W1");
        s.Report("W1", "Newton");
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        Assert.Equal(("working", "colony-center", false, true), Summary(Newton(s)));
    }

    [Fact]
    public void After_done_and_the_walk_Newton_sleeps_in_his_house()
    {
        using var s = new PresenceScenario("W1");
        s.Report("W1", "Newton");
        s.Clock.Advance(TimeSpan.FromMinutes(1));
        s.Report("W1", "Newton", kind: "done");
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        Assert.Equal(("sleeping", null, true, false), Summary(Newton(s)));
    }

    [Fact]
    public void Silent_for_the_expiry_time_Newton_goes_home_and_sleeps()
    {
        using var s = new PresenceScenario("W1");
        s.Report("W1", "Newton");
        s.Clock.Advance(TimeSpan.FromMinutes(31));

        Assert.Equal(("sleeping", null, true, false), Summary(Newton(s)));
    }

    [Fact]
    public void Picard_is_matched_by_name_without_regard_to_case_and_stays_at_the_center_with_no_report()
    {
        using var s = new PresenceScenario("W1");
        var picard = new AgentDefinition("picard", "house:picard", ["farm"]);
        var row = Assert.Single(
            new PresenceCalculator(s.Script.Store("main"), new FakeAgentDirectory(picard), s.Places, s.Clock).Snapshot().ToJson()["rows"]!.AsArray());

        Assert.Equal(("working", "colony-center", false, false), Summary(row!));
    }
}
