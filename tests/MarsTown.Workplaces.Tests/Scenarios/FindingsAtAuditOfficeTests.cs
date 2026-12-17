using System.Text.Json.Nodes;
using MarsTown.Store.Tests.Harness;
using MarsTown.Workplaces.Tests.Harness;

namespace MarsTown.Workplaces.Tests.Scenarios;

/// <summary>
/// 014 T058 (amendment A1, FR-016, contract A1): every open finding is listed at the audit office with its feature,
/// whatever feature it names; no other place has a <c>findings</c> key. Replaces T052's routing to a feature's building.
/// The audit office is among the places while Scrooge stands there, so each case ends with a report naming no feature.
/// </summary>
public sealed partial class WorkplaceColonyTests
{
    private const string Site004 = "construction-site:004-map-ui-shell";

    private void TwoSpecs()
    {
        Write("specs/004-map-ui-shell/spec.md", "# Feature Specification: Map\n\n**Status**: Draft\n");
        Write("specs/005-agent-presence/spec.md", "# Feature Specification: Agents\n\n**Status**: Draft\n");
    }

    private static List<string> FindingIds(JsonObject colony, string place) =>
        [.. (colony["places"]!.AsArray().SingleOrDefault(p => (string)p!["id"]! == place)?["findings"] as JsonArray ?? []).Select(f => (string)f!["id"]!)];

    [Fact]
    public void A1_a_finding_naming_a_feature_with_a_building_is_listed_at_the_audit_office_with_its_feature()
    {
        TwoSpecs();
        Report(Reports.Finding("F-1", "Tasks ticked in a Draft spec", feature: "004"));
        Report(Reports.Started("Scrooge"));

        var colony = Colony();

        JsonAssert.Equal(
            """[{"id":"F-1","title":"Tasks ticked in a Draft spec","needs_decision":false,"feature":"004"}]""",
            Place(colony, "audit-office")["findings"]);
        Assert.False(Place(colony, Site004).AsObject().ContainsKey("findings"));
    }

    [Fact]
    public void A1_findings_for_two_features_and_one_for_none_are_all_at_the_audit_office_in_event_order()
    {
        TwoSpecs();
        Report(Reports.Finding("F-1", "a", feature: "005-agent-presence"));
        Report(Reports.Finding("F-2", "b", feature: "4"));
        Report(Reports.Finding("F-3", "c"));
        Report(Reports.Started("Scrooge"));

        var colony = Colony();

        Assert.Equal(["F-1", "F-2", "F-3"], FindingIds(colony, "audit-office"));
        Assert.Equal(["005-agent-presence", "4", null], (Place(colony, "audit-office")["findings"] as JsonArray ?? []).Select(f => (string?)f!["feature"]));
        Assert.Equal(["audit-office"], colony["places"]!.AsArray().Where(p => p!.AsObject().ContainsKey("findings")).Select(p => (string)p!["id"]!));
    }

    [Fact]
    public void A1_a_resolved_removes_the_entry_from_the_audit_office()
    {
        TwoSpecs();
        Report(Reports.Finding("F-1", "a", feature: "004"));
        Report(Reports.Finding("F-2", "b", feature: "004"));
        Report(Reports.Resolved("F-1", agent: "Scrooge"));
        Report(Reports.Started("Scrooge"));

        Assert.Equal(["F-2"], FindingIds(Colony(), "audit-office"));
    }

    /// <summary>T064: findings do not move Scrooge; he stands at the building his report names, the beacon counts either way.</summary>
    [Fact]
    public void T064_with_open_findings_Scrooge_still_stands_at_the_building_his_report_names()
    {
        TwoSpecs();
        Report(Reports.Finding("F-1", "a", feature: "005"));
        var atBuilding = Reports.Started("Scrooge");
        atBuilding["feature"] = "004";
        Report(atBuilding);

        var colony = Colony();

        var scrooge = colony["agents"]!.AsArray().Single(a => (string)a!["name"]! == "Scrooge")!;
        Assert.Equal(Site004, (string?)scrooge["place"]);
        Assert.Equal(("audit-office", 1), ((string?)Beacon(colony, "scrooge-finding")?["place"], (int?)Beacon(colony, "scrooge-finding")?["count"]));
        Assert.All(colony["places"]!.AsArray(), p => Assert.False(p!.AsObject().ContainsKey("findings") && (string)p!["id"]! != "audit-office"));

        Report(Reports.Started("Scrooge"));
        var later = Colony();

        Assert.Equal("audit-office", (string?)later["agents"]!.AsArray().Single(a => (string)a!["name"]! == "Scrooge")!["place"]);
        Assert.Equal(["F-1"], FindingIds(later, "audit-office"));
    }

    [Fact]
    public void A1_a_colony_without_findings_is_unchanged_by_the_contributor()
    {
        TwoSpecs();
        Report(Reports.Started("Scrooge"));

        Assert.Equal(ColonyText(withContributor: false), ColonyText());
    }
}
