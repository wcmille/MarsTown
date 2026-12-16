using System.Text.Json.Nodes;
using MarsTown.Colony;
using MarsTown.Colony.Sources;
using MarsTown.Farm.Adapters;
using MarsTown.Farm.Days;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Farm.Tests.Scenarios;

public sealed class ColonySourceAdapterTests : IDisposable
{
    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();

    public ColonySourceAdapterTests()
    {
        var spec = Path.Combine(repo.MainPath, "specs", "001-thing");
        Directory.CreateDirectory(spec);
        File.WriteAllText(Path.Combine(spec, "spec.md"), "# Feature Specification: Thing\n\n**Status**: Draft\n");
    }

    private ColonyStore Store() => new(RepositoryLocator.Locate(repo.MainPath), clock);

    [Fact]
    public void The_snapshot_colony_is_feature_3s_colony_and_MarsTown_raises_no_warning()
    {
        new StoreGameEvents(Store()).Record(new GameEvent(GameEvent.NewDayOk, 1, null, "Sol 1 begins."));
        Store().Report("""{"template_version":1,"actor":"agent","agent":"Ghost","kind":"progress","message":"here"}""");

        var json = new ColonySourceAdapter(new StoreReader(Store())).DeriveColonyJson(repo.MainPath);

        Assert.Equal(ColonyJson.Write(ColonyOpener.Open(repo.MainPath, new StoreReader(Store()))), json);
        var warnings = JsonNode.Parse(json)!["warnings"]!.AsArray().Select(w => w!.ToJsonString()).ToList();
        Assert.Contains(warnings, w => w.Contains("Ghost", StringComparison.Ordinal));
        Assert.DoesNotContain(warnings, w => w.Contains("MarsTown", StringComparison.Ordinal));
    }

    public void Dispose() => repo.Dispose();
}
