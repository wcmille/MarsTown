using System.Text.Json.Nodes;
using MarsTown.Desk;
using MarsTown.Desk.Beacons;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Desk.Tests;

public sealed class BeaconRegistryTests
{
    private static readonly DeskContext Context = new("C:/fixture");

    private sealed class FakeKind(string name, string label, params BeaconItem[] items) : IBeaconKind
    {
        public string Name => name;

        public string Label => label;

        public IReadOnlyList<BeaconItem> List(DeskContext context) => items;
    }

    private static JsonNode? Desk(BeaconRegistry registry) => JsonNode.Parse(DeskView.Write(registry, Context));

    [Fact]
    public void A_registered_kind_appears_with_its_count_and_items()
    {
        var registry = new BeaconRegistry();
        registry.Register(new FakeKind("fake", "Fake things",
            new BeaconItem("thing one", "Hodor", "2026-12-16T10:00:00Z", false, "first"),
            new BeaconItem("thing two", "Picard", "2026-12-16T11:00:00Z", true, "second")));

        JsonAssert.Equal("""
            {"desk":{"nothing_waiting":false,"beacons":[
              {"kind":"fake","label":"Fake things","count":2,"items":[
                {"subject":"thing one","raised_by":"Hodor","raised_at":"2026-12-16T10:00:00Z","deferred":false,"text":"first"},
                {"subject":"thing two","raised_by":"Picard","raised_at":"2026-12-16T11:00:00Z","deferred":true,"text":"second"}]}]}}
            """, Desk(registry));
    }

    [Fact]
    public void Kinds_with_no_items_are_omitted_and_order_is_registration_order()
    {
        var registry = new BeaconRegistry();
        registry.Register(new FakeKind("zeta", "Zeta", new BeaconItem("z", "Hodor", null, false, "z")));
        registry.Register(new FakeKind("empty", "Empty"));
        registry.Register(new FakeKind("alpha", "Alpha", new BeaconItem("a", "Hodor", null, false, "a")));

        var kinds = Desk(registry)!["desk"]!["beacons"]!.AsArray().Select(b => (string)b!["kind"]!).ToArray();

        Assert.Equal(["zeta", "alpha"], kinds);
    }

    [Fact]
    public void Items_are_listed_oldest_first_with_unknown_times_first()
    {
        var registry = new BeaconRegistry();
        registry.Register(new FakeKind("fake", "Fake",
            new BeaconItem("late", "Hodor", "2026-12-16T12:00:00Z", false, "late"),
            new BeaconItem("unknown", "spec file", null, false, "unknown"),
            new BeaconItem("early", "Hodor", "2026-12-16T09:00:00Z", false, "early")));

        var subjects = Desk(registry)!["desk"]!["beacons"]![0]!["items"]!.AsArray().Select(i => (string)i!["subject"]!).ToArray();

        Assert.Equal(["unknown", "early", "late"], subjects);
    }

    [Fact]
    public void Nothing_waiting_gives_no_beacons()
    {
        var registry = new BeaconRegistry();
        registry.Register(new FakeKind("empty", "Empty"));

        JsonAssert.Equal("""{"desk":{"nothing_waiting":true,"beacons":[]}}""", Desk(registry));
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
