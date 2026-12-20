using MarsTown.Colony.Permissions;
using MarsTown.Colony.Sources;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Colony.Tests.Floyd;

public sealed class ActionServiceRefuseTests : IDisposable
{
    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();
    private readonly ColonyStore store;

    public ActionServiceRefuseTests()
    {
        store = new ColonyStore(RepositoryLocator.Locate(repo.MainPath), clock);
    }

    public void Dispose() => repo.Dispose();

    [Fact]
    public void Refuse_with_blank_feature_records_decision_without_feature()
    {
        var writer = new StoreWriter(store);
        var reader = new StoreReader(store);
        var service = new ActionService(PermissionTable.Default, repo.MainPath, reader, writer, clock);

        var result = service.Act(new ActionRequest(PermissionTable.MarkPlanned, "agent", Feature: "   "));

        Assert.Equal(ActionResult.Refused, result.Status);
        var decision = Assert.Single(reader.LatestPerAgent());
        Assert.Equal("decision", decision.Kind);
        Assert.Null(decision.Feature);
    }
}
