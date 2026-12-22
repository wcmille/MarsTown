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
    public void The_document_is_compact_with_text_written_as_is_items_in_order_and_one_final_line_feed()
    {
        var registry = new BeaconRegistry();
        registry.Register(new ItemsKind(
            new BeaconItem("2", "café <b> & 'x'", "Hodor", "2026-01-02T00:00:00Z", false, "second"),
            new BeaconItem("1", "first", "Hodor", "2026-01-01T00:00:00Z", true, "first", "a note")));

        var json = DeskView.Write(registry, DeskContext.Open(fixture.Folder, fixture.Store));

        Assert.EndsWith(
            "\"items\":[{\"ref\":\"1\",\"subject\":\"first\",\"raised_by\":\"Hodor\",\"raised_at\":\"2026-01-01T00:00:00Z\",\"deferred\":true,\"text\":\"first\",\"note\":\"a note\"},"
            + "{\"ref\":\"2\",\"subject\":\"café <b> & 'x'\",\"raised_by\":\"Hodor\",\"raised_at\":\"2026-01-02T00:00:00Z\",\"deferred\":false,\"text\":\"second\",\"note\":null}]}]}}\n",
            json);
        Assert.Equal(json.Length - 1, json.IndexOf('\n', StringComparison.Ordinal));
        Assert.DoesNotContain('\r', json);
    }

    private sealed class ItemsKind(params BeaconItem[] items) : IBeaconKind
    {
        public string Name => "items";

        public string Label => "Items";

        public IReadOnlyList<BeaconItem> List(DeskContext context) => items;
    }

    [Fact]
    public void A_kind_with_no_fields_ends_its_beacon_after_the_items()
    {
        var json = Write();

        Assert.EndsWith("\"note\":null}]}]}}\n", json);
    }
}
