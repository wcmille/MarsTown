using System.Text.Json.Nodes;
using MarsTown.Desk.Beacons;
using MarsTown.Desk.Tests.Harness;

namespace MarsTown.Desk.Tests.Scenarios;

/// <summary>Pins how a beacon writes the fields its kind adds after the items: in order, a null value as JSON null, any other value as written.</summary>
public sealed class BeaconFieldsPinTests : IDisposable
{
    private readonly DeskFixture fixture = new();

    private sealed class FieldsKind(IReadOnlyList<KeyValuePair<string, JsonNode?>> fields) : IBeaconKind
    {
        public string Name => "fields";

        public string Label => "Fields";

        public IReadOnlyList<BeaconItem> List(DeskContext context) => [new("7", "subject", "Hodor", null, false, "text")];

        public IReadOnlyList<KeyValuePair<string, JsonNode?>> Fields(DeskContext context) => fields;
    }

    public void Dispose() => fixture.Dispose();

    private string Write(params KeyValuePair<string, JsonNode?>[] fields)
    {
        var registry = new BeaconRegistry();
        registry.Register(new FieldsKind(fields));
        return DeskView.Write(registry, DeskContext.Open(fixture.Folder, fixture.Store));
    }

    [Fact]
    public void A_kinds_fields_follow_the_items_in_order_with_null_written_as_null()
    {
        var json = Write(
            new("gap", null),
            new("nested", new JsonObject { ["a"] = 1, ["b"] = new JsonArray(true, "x") }),
            new("text", "plain"));

        Assert.EndsWith("],\"gap\":null,\"nested\":{\"a\":1,\"b\":[true,\"x\"]},\"text\":\"plain\"}]}}\n", json);
    }

    [Fact]
    public void A_kind_with_no_fields_ends_its_beacon_after_the_items()
    {
        var json = Write();

        Assert.EndsWith("\"note\":null}]}]}}\n", json);
    }
}
