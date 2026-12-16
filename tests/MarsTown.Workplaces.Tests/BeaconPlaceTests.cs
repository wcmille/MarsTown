using MarsTown.Desk;
using MarsTown.Desk.Beacons;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;
using MarsTown.Workplaces.Tests.Harness;

namespace MarsTown.Workplaces.Tests;

/// <summary>
/// 014 T060 (amendment A1, FR-015, FR-016, contract A1): Xavier's beacon floats over the review office, Scrooge's over
/// the audit office and counts every open finding; a finding that needs a decision says so in its note.
/// </summary>
public sealed class BeaconPlaceTests : IDisposable
{
    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();

    public BeaconPlaceTests() => Directory.CreateDirectory(Path.Combine(repo.MainPath, "specs"));

    public void Dispose() => repo.Dispose();

    private ColonyStore Store => new(RepositoryLocator.Locate(repo.MainPath), clock);

    private void Report(System.Text.Json.Nodes.JsonObject report)
    {
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.IsType<ReportStored>(Store.Report(report.ToJsonString()));
    }

    private IReadOnlyList<BeaconItem> Items(IBeaconKind kind) => kind.List(new DeskContext(repo.MainPath, MarsTown.Colony.ColonyOpener.Open(repo.MainPath, null), Store));

    [Fact]
    public void Xavier_suggestions_float_over_the_review_office_and_Scrooge_findings_over_the_audit_office()
    {
        Assert.Equal(("review-office", "audit-office"), (((IBeaconKind)new XavierSuggestionBeaconKind()).Place, ((IBeaconKind)new ScroogeFindingBeaconKind()).Place));
    }

    [Fact]
    public void Scrooge_beacon_counts_every_open_finding_and_marks_those_that_need_a_decision()
    {
        Report(Reports.Finding("F-1", "plain"));
        Report(Reports.Finding("F-2", "decide", needsDecision: true));
        Report(Reports.Finding("F-3", "also plain", needsDecision: false));

        var kind = new ScroogeFindingBeaconKind();
        var items = Items(kind);

        Assert.Equal(["F-1", "F-2", "F-3"], items.Select(i => i.Ref));
        Assert.Equal([null, "needs a decision", null], items.Select(i => i.Note));
        Assert.Equal("Scrooge: 3", ((IBeaconKind)kind).LabelFor(items));
    }

    [Fact]
    public void One_finding_without_a_decision_gives_a_beacon_labeled_with_its_title()
    {
        Report(Reports.Finding("F-1", "Roadmap lists 011 before 010"));

        var kind = new ScroogeFindingBeaconKind();
        var items = Items(kind);

        Assert.Equal("Scrooge: Roadmap lists 011 before 010", ((IBeaconKind)kind).LabelFor(items));
    }

    [Fact]
    public void No_open_finding_and_no_open_suggestion_give_no_items()
    {
        Report(Reports.Finding("F-1", "plain"));
        Report(Reports.Resolved("F-1", agent: "Scrooge"));

        Assert.Empty(Items(new ScroogeFindingBeaconKind()));
        Assert.Empty(Items(new XavierSuggestionBeaconKind()));
    }
}
