using System.Text.Json.Nodes;
using MarsTown.Desk.Beacons;
using MarsTown.Desk.Tests.Harness;

namespace MarsTown.Desk.Tests;

/// <summary>T034 (FR-014, contracts/desk-actions.md amendment): every beacon names the place it floats over.</summary>
public sealed class BeaconPlaceTests : IDisposable
{
    private readonly DeskFixture fixture = new();

    private sealed class FakeKind(string name, params BeaconItem[] items) : IBeaconKind
    {
        public string Name => name;

        public string Label => name;

        public IReadOnlyList<BeaconItem> List(DeskContext context) => items;
    }

    private sealed class PlacedKind(string name, string place, params BeaconItem[] items) : IBeaconKind
    {
        public string Name => name;

        public string Label => name;

        public string Place => place;

        public IReadOnlyList<BeaconItem> List(DeskContext context) => items;
    }

    private static BeaconItem Item(string id) => new(id, "subject " + id, "Hodor", null, false, "text " + id);

    public void Dispose() => fixture.Dispose();

    private JsonNode Desk(BeaconRegistry registry) =>
        JsonNode.Parse(DeskView.Write(registry, DeskContext.Open(fixture.Folder, fixture.Store)))!["desk"]!;

    [Fact]
    public void The_three_desk_kinds_float_over_the_data_core()
    {
        Assert.Equal(["data-core", "data-core", "data-core"], DeskBeacons.Default().Kinds.Select(k => k.Place));
    }

    [Fact]
    public void A_kind_that_names_no_place_gets_data_core_and_one_that_names_a_place_gets_it()
    {
        var registry = new BeaconRegistry();
        registry.Register(new FakeKind("plain", Item("1")));
        registry.Register(new PlacedKind("office", "review-office", Item("2")));

        var beacons = Desk(registry)["beacons"]!.AsArray();

        Assert.Equal(["data-core", "review-office"], beacons.Select(b => (string?)b!["place"]));
    }

    [Fact]
    public void Place_comes_right_after_kind_and_is_never_missing()
    {
        var registry = new BeaconRegistry();
        registry.Register(new FakeKind("a", Item("1")));
        registry.Register(new PlacedKind("b", "audit-office", Item("2"), Item("3")));

        var beacons = Desk(registry)["beacons"]!.AsArray();

        Assert.All(beacons, b => Assert.Equal(["kind", "place", "label", "count", "items"], b!.AsObject().Select(p => p.Key)));
    }

    /// <summary>010's Carol list gives <c>place</c> among its own fields: written once, where the kind puts it.</summary>
    private sealed class PlaceInFields(params BeaconItem[] items) : IBeaconKind
    {
        public string Name => "carol-like";

        public string Label => "Carol-like";

        public IReadOnlyList<BeaconItem> List(DeskContext context) => items;

        public IReadOnlyList<KeyValuePair<string, JsonNode?>> Fields(DeskContext context) => [new("place", "colony-center"), new("state", "x")];
    }

    [Fact]
    public void A_kind_that_gives_place_in_its_own_fields_has_it_once()
    {
        var registry = new BeaconRegistry();
        registry.Register(new PlaceInFields(Item("1")));

        var beacon = Desk(registry)["beacons"]![0]!.AsObject();

        Assert.Equal(["kind", "label", "count", "items", "place", "state"], beacon.Select(p => p.Key));
        Assert.Equal("colony-center", (string?)beacon["place"]);
    }

    [Fact]
    public void A_desk_with_no_items_is_unchanged()
    {
        var registry = new BeaconRegistry();
        registry.Register(new PlacedKind("office", "review-office"));

        var context = DeskContext.Open(fixture.Folder, fixture.Store);

        Assert.Equal(DeskView.Write(new BeaconRegistry(), context), DeskView.Write(registry, context));
        Assert.DoesNotContain("place", DeskView.Write(registry, context), StringComparison.Ordinal);
    }
}
