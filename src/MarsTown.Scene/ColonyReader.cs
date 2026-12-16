using System.Globalization;
using System.Text.Json;

namespace MarsTown.Scene;

/// <summary>
/// Reads 003's colony JSON (specs/004-map-ui-shell/contracts/colony-input.md) into a <see cref="ColonyView"/>.
/// Unknown fields are ignored; missing or wrongly typed fields take their defaults; bad input gives an empty colony.
/// It never throws on its input (FR-008).
/// </summary>
public static class ColonyReader
{
    /// <summary>The newest colony model version this map reads.</summary>
    public const int KnownModelVersion = 1;

    private static readonly HashSet<string> ReservedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Watney", "Commander", "StatusSync", "MarsTown",
    };

    public static ColonyView Read(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return ColonyView.Empty;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            return document.RootElement.ValueKind == JsonValueKind.Object ? ReadRoot(document.RootElement) : ColonyView.Empty;
        }
        catch (JsonException)
        {
            return ColonyView.Empty;
        }
    }

    private static ColonyView ReadRoot(JsonElement root)
    {
        var version = Int(root, "model_version") ?? 0;
        if (version > KnownModelVersion)
        {
            var refusal = string.Create(
                CultureInfo.InvariantCulture,
                $"This colony was written by a newer MarsTown (model version {version}); this map reads version {KnownModelVersion}.");
            return ColonyView.Empty with { ModelVersion = version, Refusal = refusal };
        }

        return new ColonyView(
            version,
            Objects(root, "features").Select(ReadFeature).ToList(),
            Objects(root, "agents").Select(ReadAgent).OfType<AgentView>().ToList(),
            Objects(root, "warnings").Select(w => new WarningView(Str(w, "code"), Str(w, "subject"), Str(w, "message"))).ToList(),
            Objects(root, "objects").Select(o => Str(o, "kind")).OfType<string>().Distinct(StringComparer.Ordinal).ToList(),
            null);
    }

    private static FeatureView ReadFeature(JsonElement f) => new(
        Str(f, "id"),
        Int(f, "number"),
        Str(f, "name"),
        Str(f, "status"),
        Bool(f, "status_synced"),
        Str(f, "stage"),
        Int(f, "tasks_done") ?? 0,
        Int(f, "tasks_remaining") ?? 0,
        Bool(f, "placeholder_height") ?? false,
        Double(f, "progress") ?? 0.0);

    private static AgentView? ReadAgent(JsonElement a)
    {
        var name = Str(a, "name");
        return string.IsNullOrWhiteSpace(name) || ReservedNames.Contains(name) ? null : new AgentView(name, Str(a, "house"), Str(a, "place"));
    }

    private static IEnumerable<JsonElement> Objects(JsonElement parent, string name) =>
        parent.TryGetProperty(name, out var list) && list.ValueKind == JsonValueKind.Array
            ? list.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.Object)
            : [];

    private static string? Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static int? Int(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i) ? i : null;

    private static double? Double(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : null;

    private static bool? Bool(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind is JsonValueKind.True or JsonValueKind.False ? v.GetBoolean() : null;
}
