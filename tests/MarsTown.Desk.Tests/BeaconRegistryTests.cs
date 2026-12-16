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

    public void Dispose() => fixture.Dispose();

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
            [{"kind":"fake","label":"Fake things","count":2,"items":[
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
