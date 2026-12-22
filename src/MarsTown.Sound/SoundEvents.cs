using System.Text.Json;

namespace MarsTown.Sound;

/// <summary>A history event as the sound code sees it: its id and its kind, never its text (015 edge cases).</summary>
public sealed record SoundEvent(long Id, SoundKind Kind);

/// <summary>
/// Reads the store's history rows (002 <c>marstown query --history</c>, template v2) into sound events. Only the event
/// id, the kind and the detail fields that name a kind are read; <c>message</c> and other text never are (FR-002).
/// </summary>
public static class SoundEvents
{
    /// <summary>008's successful Start new day: a <c>progress</c> row whose <c>detail.event</c> is this.</summary>
    public const string NewDayOk = "new_day_ok";

    /// <summary>The sound events of the rows, a bare array or <c>{"rows": [...]}</c>; bad input gives none.</summary>
    public static IReadOnlyList<SoundEvent> Read(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            var rows = root.ValueKind == JsonValueKind.Array ? root
                : root.ValueKind == JsonValueKind.Object && root.TryGetProperty("rows", out var r) && r.ValueKind == JsonValueKind.Array ? r
                : default;
            return rows.ValueKind == JsonValueKind.Array ? [.. rows.EnumerateArray().SelectMany(Kinds)] : [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static IEnumerable<SoundEvent> Kinds(JsonElement row)
    {
        if (row.ValueKind != JsonValueKind.Object || Text(row, "kind") is not { } kind)
        {
            yield break;
        }

        var id = Number(row, "event_id") ?? Number(row, "id") ?? 0;
        var detail = row.TryGetProperty("detail", out var d) && d.ValueKind == JsonValueKind.Object ? d : (JsonElement?)null;
        foreach (var sound in KindsOf(kind, detail))
        {
            yield return new SoundEvent(id, sound);
        }
    }

    private static IEnumerable<SoundKind> KindsOf(string kind, JsonElement? detail)
    {
        switch (kind)
        {
            case "started":
                yield return SoundKind.AgentStarts;
                break;
            case "bug_found":
                yield return SoundKind.AlienFound;
                break;
            case "decision_request":
                yield return SoundKind.DecisionRequest;
                break;
            case "progress" when detail is { } p && Text(p, "event") == NewDayOk:
                yield return SoundKind.SolRollover;
                break;
            case "spec_status" when detail is { } s && Text(s, "status") == "Planned":
                yield return SoundKind.MarkPlanned;
                break;
            case "decision" when detail is { } c && c.TryGetProperty("refused", out var refused) && refused.ValueKind == JsonValueKind.True:
                yield return SoundKind.WatneyDeclines;
                break;
            case "test_result" when detail is { } t:
                var results = Results(t);
                if (results.Contains("red"))
                {
                    yield return SoundKind.TestRed;
                }

                if (results.Contains("green"))
                {
                    yield return SoundKind.TestGreen;
                }

                break;
        }
    }

    /// <summary>The <c>result</c> words of a test run's results (template v2 section 4.2).</summary>
    private static HashSet<string> Results(JsonElement detail) =>
        detail.TryGetProperty("results", out var results) && results.ValueKind == JsonValueKind.Array
            ? [.. results.EnumerateArray().Where(r => r.ValueKind == JsonValueKind.Object).Select(r => Text(r, "result")).OfType<string>()]
            : [];

    private static string? Text(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static long? Number(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt64(out var n) ? n : null;
}
