using System.Text.Json.Nodes;
using MarsTown.Colony;
using MarsTown.Colony.Sources;
using MarsTown.Desk;
using MarsTown.Desk.Beacons;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;
using MarsTown.Workplaces.Tests.Harness;

namespace MarsTown.Workplaces.Tests.Scenarios;

/// <summary>
/// T013, T017: spec US2.1-US2.4 through 003's colony JSON with 006's desk section (contracts/workplace-data.md):
/// <c>places[].findings</c> of the audit office and the <c>xavier-suggestion</c> and <c>scrooge-finding</c> beacons.
/// </summary>
public sealed class WorkplaceColonyTests : IDisposable
{
    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();

    public WorkplaceColonyTests()
    {
        Write("specs/README.md", "# Specs\n");
        Write(".claude/agents/scrooge.md", "---\nname: scrooge\n---\n");
        Write(".claude/agents/xavier.md", "---\nname: xavier\n---\n");
        Write("docs/Agent_Workplaces.md", "# Agent workplaces\n\n- scrooge: audit-office\n- xavier: review-office\n");
    }

    public void Dispose() => repo.Dispose();

    private void Write(string relative, string text)
    {
        var path = Path.Combine(repo.MainPath, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private ColonyStore Store => new(RepositoryLocator.Locate(repo.MainPath), clock);

    private (long Id, string At) Report(JsonObject report)
    {
        clock.Advance(TimeSpan.FromSeconds(1));
        var stored = Assert.IsType<ReportStored>(Store.Report(report.ToJsonString()));
        return (stored.EventId, ColonyStore.FormatTime(clock.UtcNow));
    }

    private static BeaconRegistry Registry()
    {
        var registry = DeskBeacons.Default();
        registry.Register(new XavierSuggestionBeaconKind());
        registry.Register(new ScroogeFindingBeaconKind());
        return registry;
    }

    private string ColonyText(bool withContributor = true)
    {
        var store = Store;
        IReadOnlyList<MarsTown.Colony.Contributors.IColonyContributor> contributors = withContributor
            ? [new WorkplaceContributor(store), new DeskContributor(Registry(), repo.MainPath, store)]
            : [new DeskContributor(Registry(), repo.MainPath, store)];
        return ColonyJson.Write(ColonyOpener.Open(repo.MainPath, new StoreReader(store), contributors));
    }

    private JsonObject Colony(bool withContributor = true) => JsonNode.Parse(ColonyText(withContributor))!.AsObject();

    private static JsonNode? Beacon(JsonObject colony, string kind) =>
        colony["desk"]!["beacons"]!.AsArray().SingleOrDefault(b => (string)b!["kind"]! == kind);

    private static JsonNode Place(JsonObject colony, string id) =>
        colony["places"]!.AsArray().Single(p => (string)p!["id"]! == id)!;

    [Fact]
    public void US2_1_two_suggestions_give_one_Xavier_beacon_with_count_2()
    {
        var one = Report(Reports.Suggestion("S-1", "Cache the notes"));
        var two = Report(Reports.Suggestion("S-2", "Share one brief"));

        JsonAssert.Equal(
            $$"""
            {"kind":"xavier-suggestion","place":"data-core","label":"Xavier: 2","count":2,"items":[
              {"ref":"S-1","subject":"Cache the notes","raised_by":"Xavier","raised_at":"{{one.At}}","deferred":false,"text":"Cache the notes","note":null},
              {"ref":"S-2","subject":"Share one brief","raised_by":"Xavier","raised_at":"{{two.At}}","deferred":false,"text":"Share one brief","note":null}]}
            """,
            Beacon(Colony(), "xavier-suggestion"));
    }

    [Fact]
    public void US2_2_a_resolved_suggestion_leaves_the_beacon()
    {
        Report(Reports.Suggestion("S-1", "one"));
        Report(Reports.Suggestion("S-2", "two"));
        Report(Reports.Resolved("S-1", actor: "commander"));

        var beacon = Assert.IsAssignableFrom<JsonNode>(Beacon(Colony(), "xavier-suggestion"));

        Assert.Equal(("Xavier: 1", 1, "S-2"), ((string)beacon["label"]!, (int)beacon["count"]!, (string)beacon["items"]![0]!["ref"]!));
    }

    [Fact]
    public void US2_3_a_finding_without_decision_is_listed_at_the_audit_office_and_gives_no_beacon()
    {
        Report(Reports.Finding("F-1", "Spec 007 is Draft with ticked tasks"));

        var colony = Colony();

        JsonAssert.Equal(
            """{"id":"audit-office","type":"audit-office","findings":[{"id":"F-1","title":"Spec 007 is Draft with ticked tasks","needs_decision":false}]}""",
            Place(colony, "audit-office"));
        Assert.Null(Beacon(colony, "scrooge-finding"));
    }

    [Fact]
    public void US2_4_a_finding_needing_a_decision_is_listed_and_gives_one_labeled_Scrooge_beacon()
    {
        Report(Reports.Finding("F-1", "plain"));
        var decide = Report(Reports.Finding("F-2", "Roadmap order differs from the table", needsDecision: true));

        var colony = Colony();

        JsonAssert.Equal(
            """[{"id":"F-1","title":"plain","needs_decision":false},{"id":"F-2","title":"Roadmap order differs from the table","needs_decision":true}]""",
            Place(colony, "audit-office")["findings"]);
        JsonAssert.Equal(
            $$"""
            {"kind":"scrooge-finding","place":"data-core","label":"Scrooge: Roadmap order differs from the table","count":1,"items":[
              {"ref":"F-2","subject":"Roadmap order differs from the table","raised_by":"Scrooge","raised_at":"{{decide.At}}","deferred":false,"text":"Roadmap order differs from the table","note":null}]}
            """,
            Beacon(colony, "scrooge-finding"));
    }

    [Fact]
    public void Resolving_a_decision_finding_clears_the_list_entry_and_the_beacon()
    {
        Report(Reports.Finding("F-1", "plain"));
        Report(Reports.Finding("F-2", "decide", needsDecision: true));
        Report(Reports.Resolved("F-2", agent: "Scrooge"));

        var colony = Colony();

        Assert.Equal(["F-1"], (Place(colony, "audit-office")["findings"] as JsonArray ?? []).Select(f => (string)f!["id"]!));
        Assert.Null(Beacon(colony, "scrooge-finding"));
    }

    [Fact]
    public void Two_decision_findings_give_one_beacon_labeled_with_the_agent_and_the_count()
    {
        Report(Reports.Finding("F-1", "one", needsDecision: true));
        Report(Reports.Finding("F-2", "two", needsDecision: true));

        var beacon = Assert.IsAssignableFrom<JsonNode>(Beacon(Colony(), "scrooge-finding"));

        Assert.Equal(("Scrooge: 2", 2), ((string)beacon["label"]!, (int)beacon["count"]!));
    }

    [Fact]
    public void With_no_open_item_there_is_no_findings_key_and_no_beacon_of_either_kind()
    {
        Report(Reports.Started("Scrooge"));
        Report(Reports.Started("Xavier"));

        var colony = Colony();

        Assert.All(colony["places"]!.AsArray(), p => Assert.False(p!.AsObject().ContainsKey("findings")));
        Assert.Null(Beacon(colony, "xavier-suggestion"));
        Assert.Null(Beacon(colony, "scrooge-finding"));
    }

    [Fact]
    public void Only_the_audit_office_carries_findings()
    {
        Report(Reports.Started("Xavier"));
        Report(Reports.Finding("F-1", "plain"));
        Report(Reports.Suggestion("S-1", "one"));

        var colony = Colony();

        Assert.Equal(
            ["audit-office"],
            colony["places"]!.AsArray().Where(p => p!.AsObject().ContainsKey("findings")).Select(p => (string)p!["id"]!));
        Assert.Contains(colony["places"]!.AsArray(), p => (string)p!["id"]! == "review-office");
    }

    [Fact]
    public void SC_004_each_label_names_its_agent_and_the_Xavier_label_names_the_count()
    {
        Report(Reports.Suggestion("S-1", "one"));
        Report(Reports.Suggestion("S-2", "two"));
        Report(Reports.Suggestion("S-3", "three"));
        Report(Reports.Finding("F-1", "decide", needsDecision: true));

        var colony = Colony();

        Assert.Equal("Xavier: 3", (string?)Beacon(colony, "xavier-suggestion")?["label"]);
        Assert.StartsWith("Scrooge: ", (string?)Beacon(colony, "scrooge-finding")?["label"], StringComparison.Ordinal);
    }

    [Fact]
    public void T017_the_whole_colony_is_stable_and_differs_from_the_one_without_the_contributor_only_by_the_findings_key()
    {
        Report(Reports.Suggestion("S-1", "one"));
        Report(Reports.Finding("F-1", "plain"));
        Report(Reports.Finding("F-2", "decide", needsDecision: true));

        var text = ColonyText();
        var colony = JsonNode.Parse(text)!.AsObject();

        Assert.Equal(text, ColonyText());
        Assert.Equal(["id", "type", "findings"], Place(colony, "audit-office").AsObject().Select(p => p.Key));
        Place(colony, "audit-office").AsObject().Remove("findings");
        JsonAssert.Equal(ColonyText(withContributor: false), colony);
    }

    [Fact]
    public void T017_with_nothing_open_the_colony_is_byte_for_byte_the_one_without_the_contributor()
    {
        Report(Reports.Started("Scrooge"));
        Report(Reports.Suggestion("S-1", "one", agent: "Floyd"));

        Assert.Equal(ColonyText(withContributor: false), ColonyText());
    }

    /// <summary>
    /// Open decision D14 (FR-006 "at all times"): 003 lists the audit office only while an agent is there, so once
    /// Scrooge's report expires the findings have no place to sit in the JSON. This pins today's behavior; the
    /// beacon does not depend on the place and stays.
    /// </summary>
    [Fact]
    public void D14_today_the_findings_show_only_while_the_audit_office_is_listed_and_the_beacon_stays()
    {
        Report(Reports.Finding("F-1", "decide", needsDecision: true));
        clock.Advance(TimeSpan.FromMinutes(31));

        var colony = Colony();

        Assert.DoesNotContain(colony["places"]!.AsArray(), p => (string)p!["id"]! == "audit-office");
        Assert.Equal(1, (int?)Beacon(colony, "scrooge-finding")?["count"]);
    }

    private const string Site004 = "construction-site:004-map-ui-shell";
    private const string Site005 = "construction-site:005-agent-presence";

    private void TwoSpecs()
    {
        Write("specs/004-map-ui-shell/spec.md", "# Feature Specification: Map\n\n**Status**: Draft\n");
        Write("specs/005-agent-presence/spec.md", "# Feature Specification: Agents\n\n**Status**: Draft\n");
    }

    private static List<string> FindingIds(JsonObject colony, string place) =>
        [.. (colony["places"]!.AsArray().SingleOrDefault(p => (string)p!["id"]! == place)?["findings"] as JsonArray ?? []).Select(f => (string)f!["id"]!)];

    [Fact]
    public void US2_5_a_finding_naming_a_feature_with_a_building_is_listed_at_that_building()
    {
        TwoSpecs();
        Report(Reports.Finding("F-1", "Tasks ticked in a Draft spec", feature: "004"));

        var colony = Colony();

        JsonAssert.Equal(
            """{"id":"construction-site:004-map-ui-shell","type":"construction-site","findings":[{"id":"F-1","title":"Tasks ticked in a Draft spec","needs_decision":false}]}""",
            Place(colony, Site004));
        Assert.Empty(FindingIds(colony, "audit-office"));
    }

    [Fact]
    public void US2_5_a_finding_with_no_feature_or_a_feature_with_no_building_is_listed_at_the_audit_office()
    {
        TwoSpecs();
        Report(Reports.Finding("F-1", "none"));
        Report(Reports.Finding("F-2", "no spec", feature: "099-nothing"));

        var colony = Colony();

        Assert.Equal(["F-1", "F-2"], FindingIds(colony, "audit-office"));
        Assert.Empty(FindingIds(colony, Site004));
    }

    [Fact]
    public void US2_6_findings_for_two_features_and_one_for_none_are_on_three_places_in_event_order()
    {
        TwoSpecs();
        Report(Reports.Finding("F-1", "a", feature: "005-agent-presence"));
        Report(Reports.Finding("F-2", "b", feature: "4"));
        Report(Reports.Finding("F-3", "c", feature: "005"));
        Report(Reports.Finding("F-4", "d"));

        var colony = Colony();

        Assert.Equal(["F-2"], FindingIds(colony, Site004));
        Assert.Equal(["F-1", "F-3"], FindingIds(colony, Site005));
        Assert.Equal(["F-4"], FindingIds(colony, "audit-office"));
    }

    [Fact]
    public void US2_6_a_resolved_removes_the_finding_from_the_building_that_lists_it()
    {
        TwoSpecs();
        Report(Reports.Finding("F-1", "a", feature: "004"));
        Report(Reports.Finding("F-2", "b", feature: "004"));
        Report(Reports.Resolved("F-1", agent: "Scrooge"));

        Assert.Equal(["F-2"], FindingIds(Colony(), Site004));
    }

    [Fact]
    public void A_decision_finding_at_a_building_still_gives_the_one_Scrooge_beacon()
    {
        TwoSpecs();
        Report(Reports.Finding("F-1", "decide", needsDecision: true, feature: "004"));

        var colony = Colony();

        Assert.Equal(["F-1"], FindingIds(colony, Site004));
        Assert.Equal(1, (int?)Beacon(colony, "scrooge-finding")?["count"]);
    }

    [Fact]
    public void Suggestions_and_findings_of_other_agents_are_not_on_these_beacons_or_the_office()
    {
        Report(Reports.Suggestion("S-1", "from Floyd", agent: "Floyd"));
        Report(Reports.Finding("F-1", "from Wright", needsDecision: true, agent: "Wright"));

        var colony = Colony();

        Assert.Null(Beacon(colony, "xavier-suggestion"));
        Assert.Null(Beacon(colony, "scrooge-finding"));
        Assert.All(colony["places"]!.AsArray(), p => Assert.False(p!.AsObject().ContainsKey("findings")));
    }
}
