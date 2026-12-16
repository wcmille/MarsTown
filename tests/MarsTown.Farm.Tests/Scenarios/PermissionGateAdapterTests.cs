using MarsTown.Colony.Permissions;
using MarsTown.Colony.Sources;
using MarsTown.Farm.Adapters;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Farm.Tests.Scenarios;

public sealed class PermissionGateAdapterTests : IDisposable
{
    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();

    private ColonyStore Store() => new(RepositoryLocator.Locate(repo.MainPath), clock);

    private PermissionGateAdapter Gate()
    {
        var store = Store();
        return new PermissionGateAdapter(new ActionService(PermissionTable.Default, repo.MainPath, new StoreReader(store), new StoreWriter(store), clock));
    }

    private List<System.Text.Json.Nodes.JsonObject> Refusals() =>
        [.. Store().History(new HistoryFilter { Kind = "decision" }).Rows.Where(r => r["detail"]?["refused"] is not null)];

    [Fact]
    public void The_commander_may_start_a_new_day_and_nothing_is_recorded()
    {
        var result = Gate().Check("commander", FarmSettings.StartNewDayAction);

        Assert.True(result.Allowed, result.Reason);
        Assert.Empty(Store().History(new HistoryFilter()).Rows);
    }

    [Theory]
    [InlineData("watney")]
    [InlineData("agent")]
    public void Watney_and_agents_are_refused_and_the_refusal_is_recorded_once(string actor)
    {
        var result = Gate().Check(actor, FarmSettings.StartNewDayAction);

        Assert.False(result.Allowed);
        Assert.Contains("start a new day", result.Reason, StringComparison.Ordinal);
        var refusal = Assert.Single(Refusals());
        Assert.Equal("start-new-day", refusal["detail"]!["action"]!.GetValue<string>());
        Assert.Equal(actor, refusal["detail"]!["actor"]!.GetValue<string>());
    }

    [Fact]
    public void An_unknown_actor_is_refused_without_an_error()
    {
        var result = Gate().Check("Floyd", FarmSettings.StartNewDayAction);

        Assert.False(result.Allowed);
        Assert.Contains("unknown actor", result.Reason, StringComparison.Ordinal);
    }

    public void Dispose() => repo.Dispose();
}
