using System.Text.Json.Nodes;
using MarsTown.Colony.Contributors;
using MarsTown.Colony.Model;
using MarsTown.Colony.Registry;
using MarsTown.Colony.Sources;

namespace MarsTown.Colony.Tests.Floyd;

public sealed class ColonyDeriverTests
{
    [Fact]
    public void Contribute_preserves_existing_extensions_without_duplicating_objects()
    {
        var baseModel = ColonyDeriver.Derive(new ColonySources([], [], GitState.NotARepository, StoreSnapshot.Empty(StoreState.Missing)));
        var first = new StubContributor("first", ext =>
        {
            ext.SetTopLevel("first_key", JsonValue.Create(1));
            ext.AddObject(new MapObject("beacon:one", ObjectKinds.Beacon, PlaceTypes.ColonyCenter, "One"));
        });
        var second = new StubContributor("second", ext =>
        {
            ext.SetTopLevel("second_key", JsonValue.Create(2));
        });

        var afterFirst = ColonyDeriver.Contribute(baseModel, null, [first]);
        var afterSecond = ColonyDeriver.Contribute(afterFirst, null, [second]);

        Assert.Equal(["first_key", "second_key"], afterSecond.Extensions.TopLevel.Select(p => p.Key));
        Assert.Single(afterSecond.Objects, o => o.Id == "beacon:one");
    }

    [Fact]
    public void Tentative_done_does_not_bleed_into_another_feature_with_the_same_number()
    {
        var tasks = "- [x] T001 a\n- [ ] T002 b\n- [ ] T003 c\n";
        var specs = new SpecFolder[]
        {
            new("002-alpha", "# Feature Specification: Alpha\n\n**Status**: Draft\n", false, tasks),
            new("002-beta", "# Feature Specification: Beta\n\n**Status**: Draft\n", false, tasks),
        };
        var liveProgress = new StoreEvent[]
        {
            new(
                "Hodor",
                "agent",
                "progress",
                "002-alpha",
                null,
                null,
                "2026-12-20T05:00:00Z",
                null,
                true,
                new JsonObject { ["tasks_done"] = 3 }),
        };
        var store = new StoreSnapshot(StoreState.Available, [], [], [], [], [], liveProgress);

        var model = ColonyDeriver.Derive(new ColonySources(specs, [], GitState.NotARepository, store));

        var alpha = Assert.Single(model.Features, f => f.Id == "002-alpha");
        var beta = Assert.Single(model.Features, f => f.Id == "002-beta");
        Assert.Equal(3, alpha.TasksTentativeDone);
        Assert.Null(beta.TasksTentativeDone);
    }

    private sealed class StubContributor(string name, Action<ColonyExtensions> contribute) : IColonyContributor
    {
        public string Name => name;

        public void Contribute(ColonyContext context, ColonyExtensions extensions) => contribute(extensions);
    }
}
