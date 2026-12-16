using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using MarsTown.Colony.Sources;
using MarsTown.Desk.Beacons;

namespace MarsTown.Desk;

/// <summary>
/// Writes the desk JSON section (contracts/desk-actions.md): <c>{"desk":{"nothing_waiting":..,"notes":[..],"beacons":[..]}}</c>,
/// beacons in registration order, each with the <c>place</c> it floats over, kinds with no items omitted, items oldest
/// first (unknown times first, stable).
/// Until feature 003's colony-JSON contributor hook exists this is a separate document (research R7 fallback).
/// Compact, LF, one final LF, text written as data (FR-012).
/// </summary>
public static class DeskView
{
    public static string Write(BeaconRegistry registry, DeskContext context)
    {
        ArgumentNullException.ThrowIfNull(registry);
        var beacons = registry.Kinds
            .Select(k => (Kind: k, Items: Ordered(k.List(context))))
            .Where(b => b.Items.Count > 0)
            .ToList();

        var options = new JsonWriterOptions { NewLine = "\n", Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        using var buffer = new MemoryStream();
        using (var w = new Utf8JsonWriter(buffer, options))
        {
            w.WriteStartObject();
            w.WriteStartObject("desk");
            w.WriteBoolean("nothing_waiting", beacons.Count == 0);
            w.WriteStartArray("notes");
            foreach (var note in Notes(context))
            {
                w.WriteStringValue(note);
            }

            w.WriteEndArray();
            w.WriteStartArray("beacons");
            foreach (var (kind, items) in beacons)
            {
                WriteBeacon(w, kind, items, kind.Fields(context));
            }

            w.WriteEndArray();
            w.WriteEndObject();
            w.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.ToArray()) + "\n";
    }

    /// <summary>The value of the <c>desk</c> key, for the colony JSON (<see cref="DeskContributor"/>).</summary>
    public static JsonNode Section(BeaconRegistry registry, DeskContext context) =>
        JsonNode.Parse(Write(registry, context))!["desk"]!.DeepClone();

    public const string StoreMissing = "the colony data is missing: questions and merge decisions cannot be shown";
    public const string StoreUnreadable = "the colony data cannot be read: questions and merge decisions cannot be shown";

    /// <summary>What the desk says about its sources (spec edge case "the colony store is missing", 004 handling).</summary>
    private static IEnumerable<string> Notes(DeskContext context) => context.StoreState switch
    {
        StoreState.Missing => [StoreMissing],
        StoreState.Unreadable => [StoreUnreadable],
        _ => [],
    };

    /// <summary>
    /// The beacon's place (FR-014), written after <c>kind</c>; a kind that gives <c>place</c> among its own fields
    /// (010's Carol list, <c>colony-center</c>) keeps it there instead, so the key is written once.
    /// </summary>
    private const string PlaceKey = "place";

    private static List<BeaconItem> Ordered(IReadOnlyList<BeaconItem> items) =>
        [.. items.OrderBy(i => i.RaisedAt, StringComparer.Ordinal)];

    private static void WriteBeacon(Utf8JsonWriter w, IBeaconKind kind, List<BeaconItem> items, IReadOnlyList<KeyValuePair<string, JsonNode?>> fields)
    {
        w.WriteStartObject();
        w.WriteString("kind", kind.Name);
        if (!fields.Any(f => f.Key == PlaceKey))
        {
            w.WriteString(PlaceKey, kind.Place);
        }
        w.WriteString("label", kind.LabelFor(items));
        w.WriteNumber("count", items.Count);
        w.WriteStartArray("items");
        foreach (var item in items)
        {
            w.WriteStartObject();
            w.WriteString("ref", item.Ref);
            w.WriteString("subject", item.Subject);
            w.WriteString("raised_by", item.RaisedBy);
            w.WriteString("raised_at", item.RaisedAt);
            w.WriteBoolean("deferred", item.Deferred);
            w.WriteString("text", item.Text);
            w.WriteString("note", item.Note);
            w.WriteEndObject();
        }

        w.WriteEndArray();
        foreach (var (name, value) in fields)
        {
            w.WritePropertyName(name);
            if (value is null)
            {
                w.WriteNullValue();
            }
            else
            {
                value.WriteTo(w);
            }
        }

        w.WriteEndObject();
    }
}
