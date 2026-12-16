using System.Text.Json.Nodes;
using MarsTown.Desk.Beacons;
using MarsTown.Desk.Tests.Harness;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Desk.Tests;

/// <summary>T008 (FR-001, moved-to-plan note): the beacon registry and the desk JSON section.</summary>
public sealed class BeaconRegistryTests : IDisposable
{
    private readonly DeskFixture fixture = new();

    private sealed class FakeKind(string name, string label, params BeaconItem[] items) : IBeaconKind
    {
        public string Name => name;

        public string Label => label;

        public IReadOnlyList<BeaconItem> List(DeskContext context) => items;
    }

    /// <summary>A kind of a later feature that adds its own fields after the items (010's Carol list).</summary>
    private sealed class KindWithFields(params BeaconItem[] items) : IBeaconKind
    {
        public string Name => "with-fields";

        public string Label => "With fields";

        public IReadOnlyList<BeaconItem> List(DeskContext context) => items;

        public IReadOnlyList<KeyValuePair<string, JsonNode?>> Fields(DeskContext context) =>
            [new("state", "awaiting_approval"), new("remove_count", 1), new("waiting_for", new JsonArray("Hodor"))];
    }

    /// <summary>A kind whose label depends on its items (014's "Xavier: 2").</summary>
    private sealed class CountedKind(params BeaconItem[] items) : IBeaconKind
    {
        public string Name => "counted";

        public string Label => "Counted";

        public IReadOnlyList<BeaconItem> List(DeskContext context) => items;

        public string LabelFor(IReadOnlyList<BeaconItem> listed) => $"Counted: {listed.Count}";
    }

    public void Dispose() => fixture.Dispose();

    [Fact]
    public void A_kind_may_label_its_beacon_from_its_items_and_other_kinds_keep_their_fixed_label()
    {
        var registry = new BeaconRegistry();
        registry.Register(new CountedKind(new BeaconItem("1", "one", "Xavier", null, false, "one"), new BeaconItem("2", "two", "Xavier", null, false, "two")));
        registry.Register(new FakeKind("plain", "Plain", new BeaconItem("3", "three", "Hodor", null, false, "three")));

        var beacons = Desk(registry)["beacons"]!.AsArray();

        Assert.Equal(["Counted: 2", "Plain"], beacons.Select(b => (string)b!["label"]!));
    }

    [Fact]
    public void A_kind_may_add_its_own_fields_after_the_items_and_other_kinds_add_none()
    {
        var registry = new BeaconRegistry();
        registry.Register(new KindWithFields(new BeaconItem("1", "one", "Carol", null, false, "first")));
        registry.Register(new FakeKind("plain", "Plain", new BeaconItem("2", "two", "Hodor", null, false, "second")));

        var beacons = Desk(registry)["beacons"]!.AsArray();

        Assert.Equal(["kind", "place", "label", "count", "items", "state", "remove_count", "waiting_for"], beacons[0]!.AsObject().Select(p => p.Key));
        JsonAssert.Equal("""["Hodor"]""", beacons[0]!["waiting_for"]);
        Assert.Equal(["kind", "place", "label", "count", "items"], beacons[1]!.AsObject().Select(p => p.Key));
    }

    private JsonNode Desk(BeaconRegistry registry) =>
        JsonNode.Parse(DeskView.Write(registry, DeskContext.Open(fixture.Folder, fixture.Store)))!["desk"]!;

    [Fact]
    public void A_registered_kind_appears_with_its_count_and_items()
    {
        var registry = new BeaconRegistry();
        registry.Register(new FakeKind("fake", "Fake things",
            new BeaconItem("1", "thing one", "Hodor", "2026-12-16T10:00:00Z", false, "first"),
            new BeaconItem("2", "thing two", "Picard", "2026-12-16T11:00:00Z", true, "second", "a note")));

        JsonAssert.Equal("""
            [{"kind":"fake","place":"data-core","label":"Fake things","count":2,"items":[
              {"ref":"1","subject":"thing one","raised_by":"Hodor","raised_at":"2026-12-16T10:00:00Z","deferred":false,"text":"first","note":null},
              {"ref":"2","subject":"thing two","raised_by":"Picard","raised_at":"2026-12-16T11:00:00Z","deferred":true,"text":"second","note":"a note"}]}]
            """, Desk(registry)["beacons"]);
        Assert.False((bool)Desk(registry)["nothing_waiting"]!);
    }

    [Fact]
    public void Kinds_with_no_items_are_omitted_and_order_is_registration_order()
    {
        var registry = new BeaconRegistry();
        registry.Register(new FakeKind("zeta", "Zeta", new BeaconItem("z", "z", "Hodor", null, false, "z")));
        registry.Register(new FakeKind("empty", "Empty"));
        registry.Register(new FakeKind("alpha", "Alpha", new BeaconItem("a", "a", "Hodor", null, false, "a")));

        var kinds = Desk(registry)["beacons"]!.AsArray().Select(b => (string)b!["kind"]!).ToArray();

        Assert.Equal(["zeta", "alpha"], kinds);
    }

    [Fact]
    public void Items_are_listed_oldest_first_with_unknown_times_first()
    {
        var registry = new BeaconRegistry();
        registry.Register(new FakeKind("fake", "Fake",
            new BeaconItem("1", "late", "Hodor", "2026-12-16T12:00:00Z", false, "late"),
            new BeaconItem("2", "unknown", "spec file", null, false, "unknown"),
            new BeaconItem("3", "early", "Hodor", "2026-12-16T09:00:00Z", false, "early")));

        var subjects = Desk(registry)["beacons"]![0]!["items"]!.AsArray().Select(i => (string)i!["subject"]!).ToArray();

        Assert.Equal(["unknown", "early", "late"], subjects);
    }

    [Fact]
    public void Nothing_waiting_gives_no_beacons()
    {
        var registry = new BeaconRegistry();
        registry.Register(new FakeKind("empty", "Empty"));

        var desk = Desk(registry);

        Assert.True((bool)desk["nothing_waiting"]!);
        Assert.Empty(desk["beacons"]!.AsArray());
    }

    [Fact]
    public void Registering_a_name_twice_is_refused_naming_it()
    {
        var registry = new BeaconRegistry();
        registry.Register(new FakeKind("fake", "Fake"));

        var error = Assert.Throws<ArgumentException>(() => registry.Register(new FakeKind("fake", "Other")));

        Assert.Contains("fake", error.Message);
    }

    [Fact]
    public void Registered_kinds_are_listed_in_order()
    {
        var registry = new BeaconRegistry();
        var first = new FakeKind("first", "First");
        var second = new FakeKind("second", "Second");
        registry.Register(first);
        registry.Register(second);

        Assert.Equal([first, second], registry.Kinds);
    }
}
