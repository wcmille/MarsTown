using System.Text.Json.Nodes;
using MarsTown.Colony.Model;
using MarsTown.Presence;

namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>
/// Feature 014 T047 (FR-012, research R14): Scrooge stands at the building of the feature his report names, as Hodor
/// does; the audit office is the fallback. Through 005's real place directory over a colony with two features.
/// </summary>
public sealed class ScroogeAtBuildingTests
{
    private const string Site004 = "construction-site:004-map-ui-shell";
    private const string Site005 = "construction-site:005-agent-presence";

    private static readonly AgentDefinition Scrooge = new("Scrooge", "house:Scrooge", ["audit-office"]);
    private static readonly AgentDefinition Xavier = new("Xavier", "house:Xavier", ["review-office"]);

    private static readonly ColonyModel TwoFeatures = new(
        [Feature("004-map-ui-shell", 4), Feature("005-agent-presence", 5)], [], [], [], [], [], [], []);

    private static Feature Feature(string id, int number) =>
        new(id, number, id, "Planned", "Planned", true, "solid", 1, 1, false, 0.5);

    private static JsonArray Rows(PresenceScenario s, params AgentDefinition[] agents) =>
        new PresenceCalculator(s.Script.Store("main"), new FakeAgentDirectory(agents), new ColonyPlaceDirectory(TwoFeatures), s.Clock)
            .Snapshot().ToJson()["rows"]!.AsArray();

    private static JsonNode Row(PresenceScenario s, string agent, params AgentDefinition[] agents) =>
        Assert.Single(Rows(s, agents), r => (string?)r!["agent"] == agent)!;

    private static (string?, string?, bool, bool, string?) Summary(JsonNode row) =>
        ((string?)row["state"], (string?)row["place"], (bool)row["at_house"]!, (bool)row["inside_building"]!, (string?)row["note"]);

    [Theory]
    [InlineData("004-map-ui-shell")]
    [InlineData("004")]
    [InlineData("4")]
    public void A_Scrooge_report_naming_a_feature_puts_him_working_inside_its_building(string feature)
    {
        using var s = new PresenceScenario("W1");
        s.Report("W1", "Scrooge", feature: feature);
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        Assert.Equal(("working", Site004, false, true, null), Summary(Row(s, "Scrooge", Scrooge)));
    }

    [Fact]
    public void Scrooge_walks_from_his_house_to_the_building_on_arrival_and_back_at_expiry()
    {
        using var s = new PresenceScenario("W1");
        s.Report("W1", "Scrooge", feature: "004-map-ui-shell");
        s.Clock.Advance(TimeSpan.FromSeconds(3));

        s.Expect(
            """{"from":"house:Scrooge","to":"construction-site:004-map-ui-shell","started_at":"2026-12-16T10:00:00.000Z","ends_at":"2026-12-16T10:00:10.000Z","reason":"arrival"}""",
            Row(s, "Scrooge", Scrooge)["walk"]);

        s.Clock.Advance(TimeSpan.FromMinutes(30) - TimeSpan.FromSeconds(3));
        s.Expect(
            """{"from":"construction-site:004-map-ui-shell","to":"house:Scrooge","started_at":"2026-12-16T10:30:00.000Z","ends_at":"2026-12-16T10:30:10.000Z","reason":"expiry"}""",
            Row(s, "Scrooge", Scrooge)["walk"]);
    }

    [Fact]
    public void With_no_feature_Scrooge_works_at_the_audit_office()
    {
        using var s = new PresenceScenario("W1");
        s.Report("W1", "Scrooge");
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        Assert.Equal(("working", "audit-office", false, false, null), Summary(Row(s, "Scrooge", Scrooge)));
    }

    [Fact]
    public void A_feature_with_no_spec_gives_the_audit_office_and_the_note()
    {
        using var s = new PresenceScenario("W1");
        s.Report("W1", "Scrooge", feature: "099-nothing");
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        Assert.Equal(("working", "audit-office", false, false, "no building for 099-nothing"), Summary(Row(s, "Scrooge", Scrooge)));
    }

    [Fact]
    public void A_Scrooge_report_naming_another_type_is_unchanged()
    {
        using var s = new PresenceScenario("W1");
        s.Report("W1", "Scrooge", feature: "004-map-ui-shell", placeType: "review-office");
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        Assert.Equal(("working", null, true, false, "type not in this agent's Workplace list"), Summary(Row(s, "Scrooge", Scrooge)));
    }

    [Fact]
    public void D15_Xavier_naming_a_feature_still_works_at_the_review_office()
    {
        using var s = new PresenceScenario("W1");
        s.Report("W1", "Xavier", feature: "004-map-ui-shell");
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        Assert.Equal(("working", "review-office", false, false, null), Summary(Row(s, "Xavier", Xavier)));
    }

    [Fact]
    public void US1_9_Scrooge_in_three_worktrees_stands_at_two_buildings_and_the_audit_office_in_path_order()
    {
        using var s = new PresenceScenario("W1", "W2", "W3");
        s.Report("W3", "Scrooge");
        s.Report("W2", "Scrooge", feature: "005");
        s.Report("W1", "Scrooge", feature: "004");
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        var rows = Rows(s, Scrooge);

        Assert.Equal(
            [("Scrooge (b1)", Site004), ("Scrooge (b2)", Site005), ("Scrooge (b3)", "audit-office")],
            rows.Select(r => ((string)r!["label"]!, (string)r["place"]!)));
    }

    [Fact]
    public void US1_7_Hodor_and_Scrooge_on_one_feature_both_stand_at_its_building()
    {
        using var s = new PresenceScenario("W1", "W2");
        s.Report("W1", "Hodor", feature: "004-map-ui-shell");
        s.Report("W2", "Scrooge", feature: "004-map-ui-shell");
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        var rows = Rows(s, FakeAgentDirectory.Hodor, Scrooge);

        Assert.Equal([("Hodor", Site004), ("Scrooge", Site004)], rows.Select(r => ((string)r!["agent"]!, (string)r["place"]!)));
    }
}
