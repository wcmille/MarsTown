using MarsTown.Colony;
using MarsTown.Colony.Contributors;
using MarsTown.Desk;
using MarsTown.Desk.Beacons;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;
using MarsTown.Workplaces.Tests.Harness;

namespace MarsTown.Workplaces.Tests;

/// <summary>One colony refresh reads the open items once for the findings field and both beacons, counted in database connections.</summary>
public sealed class OpenItemsSharingTests : IDisposable
{
    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();

    public OpenItemsSharingTests() => Directory.CreateDirectory(Path.Combine(repo.MainPath, "specs"));

    public void Dispose() => repo.Dispose();

    private ColonyStore Store => new(RepositoryLocator.Locate(repo.MainPath), clock);

    private void Report(System.Text.Json.Nodes.JsonObject report)
    {
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.IsType<ReportStored>(Store.Report(report.ToJsonString()));
    }

    [Fact]
    public void One_refresh_reads_the_open_items_once_for_the_findings_field_and_both_beacons()
    {
        Report(Reports.Suggestion("S-1", "Cache the notes"));
        Report(Reports.Finding("F-1", "Tasks disagree"));
        var single = Store;
        OpenItems.Read(single);
        var store = Store;
        var colony = ColonyOpener.Open(repo.MainPath, null);
        var extensions = new ColonyExtensions();
        var desk = new DeskContext(repo.MainPath, colony, store);

        new WorkplaceContributor(store).Contribute(new ColonyContext(colony, null), extensions);
        var suggestions = ((IBeaconKind)new XavierSuggestionBeaconKind()).List(desk);
        var findings = ((IBeaconKind)new ScroogeFindingBeaconKind()).List(desk);

        Assert.Equal(single.ReadConnections, store.ReadConnections);
        Assert.Equal(["S-1"], suggestions.Select(i => i.Ref));
        Assert.Equal(["F-1"], findings.Select(i => i.Ref));
        Assert.Single(extensions.PlaceFields("audit-office"));
    }

    [Fact]
    public void The_next_refresh_reads_the_open_items_again()
    {
        Report(Reports.Suggestion("S-1", "Cache the notes"));
        var store = Store;
        var kind = (IBeaconKind)new XavierSuggestionBeaconKind();
        Assert.Single(kind.List(new DeskContext(repo.MainPath, ColonyOpener.Open(repo.MainPath, null), store)));

        Report(Reports.Suggestion("S-2", "Share one brief"));

        Assert.Equal(2, kind.List(new DeskContext(repo.MainPath, ColonyOpener.Open(repo.MainPath, null), store)).Count);
    }
}
