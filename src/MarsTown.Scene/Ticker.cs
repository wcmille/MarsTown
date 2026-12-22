using System.Text.Json;
using static MarsTown.Scene.JsonFields;

namespace MarsTown.Scene;

/// <summary>One line of the messages ticker: who it is from, the event time, the text, and whether Watney wrote it.</summary>
public sealed record TickerLine(string Source, string Time, string Text, bool FromWatney);

/// <summary>One history row as the ticker reads it (002 `marstown query --history`, template v2).</summary>
public sealed record TickerEvent(
    long Id,
    string? Agent,
    string? Actor,
    string Kind,
    string? Feature,
    string RecordedAt,
    string? Message,
    long? ReplacesEventId,
    bool? Refused,
    string? Action,
    string? AskedBy)
{
    /// <summary>The row's <c>detail.event</c>, such as 008's <c>new_day_ok</c>.</summary>
    public string? Event { get; init; }

    /// <summary>The row's <c>detail.status</c>, as a <c>spec_status</c> row gives it.</summary>
    public string? Status { get; init; }

    /// <summary>The <c>result</c> words of a test run's <c>detail.results</c> (template v2 section 4.2).</summary>
    public EquatableArray<string> Results { get; init; }
}

/// <summary>
/// Builds ticker lines from events with templates, without a Claude session (FR-010, FR-011). It keeps nothing:
/// the lines are a function of the events. Text from the database is used as it is, never as a template.
/// </summary>
public static class Ticker
{
    public const int MaxLines = 50;
    public const string Commander = "commander";
    public const string Watney = "Watney";

    private static readonly Dictionary<string, string> Verbs = new(StringComparer.Ordinal)
    {
        ["started"] = "started work",
        ["progress"] = "reported progress",
        ["done"] = "finished work",
        ["question"] = "asked a question",
        ["bug_found"] = "found a bug",
        ["decision"] = "recorded a decision",
        ["spec_status"] = "changed a spec status",
        ["answer"] = "answered a question",
        ["decision_request"] = "asked for a merge decision",
        ["decision_acted"] = "acted on a decision",
        ["test_result"] = "reported test results",
        ["alien_closed"] = "closed a lost alien",
    };

    /// <summary>Reads history rows, either `{"rows": [...]}` or a bare array; bad input gives no events.</summary>
    public static IReadOnlyList<TickerEvent> Read(string? json)
    {
        using var document = Parse(json);
        if (document is null)
        {
            return [];
        }

        var root = document.RootElement;
        var rows = root.ValueKind == JsonValueKind.Array ? Objects(root) : Objects(root, "rows");
        return [.. rows.Select(ReadEvent).OfType<TickerEvent>()];
    }

    /// <summary>The last <see cref="MaxLines"/> lines, oldest first by event id; a narration with replaces_event_id takes that event's place.</summary>
    public static IReadOnlyList<TickerLine> Lines(IReadOnlyList<TickerEvent> events)
    {
        ArgumentNullException.ThrowIfNull(events);
        var ordered = events.OrderBy(e => e.Id).ToList();
        var ids = ordered.Select(e => e.Id).ToHashSet();
        var replacements = ordered
            .Where(e => e.Kind == "narration" && e.ReplacesEventId is long target && target != e.Id && ids.Contains(target))
            .GroupBy(e => e.ReplacesEventId!.Value)
            .ToDictionary(g => g.Key, g => g.Last());

        var hidden = replacements.Values
            .Where(n => !replacements.ContainsKey(n.Id))
            .Select(n => n.Id)
            .ToHashSet();

        var lines = new List<TickerLine>();
        foreach (var e in ordered)
        {
            if (hidden.Contains(e.Id))
            {
                continue;
            }

            lines.Add(replacements.TryGetValue(e.Id, out var narration)
                ? new TickerLine(Watney, e.RecordedAt, narration.Message ?? "", true)
                : Line(e));
        }

        return [.. lines.TakeLast(MaxLines)];
    }

    /// <summary>The model's warnings and, for an empty colony, the empty-colony line, from Watney; then the event lines.</summary>
    public static IReadOnlyList<TickerLine> Compose(ColonyView view, IReadOnlyList<TickerEvent> events)
    {
        ArgumentNullException.ThrowIfNull(view);
        var lines = view.Warnings.Where(w => w.Message is not null).Select(w => new TickerLine(Watney, "", w.Message!, true)).ToList();
        if (view.IsEmptyColony)
        {
            lines.Add(new TickerLine(Watney, "", ColonyView.EmptyColonyText, true));
        }

        lines.AddRange(Lines(events));
        return [.. lines.TakeLast(MaxLines)];
    }

    private static TickerLine Line(TickerEvent e)
    {
        if (e.Kind == "decision" && e.Refused == true)
        {
            return new TickerLine(Watney, e.RecordedAt, $"Watney declined: {e.Action ?? "an action"}, asked by {e.AskedBy ?? "someone"}", false);
        }

        var source = Source(e);
        if (e.Kind == "narration")
        {
            return new TickerLine(source, e.RecordedAt, e.Message ?? "", source == Watney);
        }

        var verb = Verbs.GetValueOrDefault(e.Kind) ?? "reported " + e.Kind;
        var text = e.Feature is null ? $"{source} {verb}" : $"{source} {verb} on feature {e.Feature}";
        return new TickerLine(source, e.RecordedAt, text, false);
    }

    private static string Source(TickerEvent e)
    {
        if (string.Equals(e.Actor, Commander, StringComparison.OrdinalIgnoreCase) || string.Equals(e.Agent, Commander, StringComparison.OrdinalIgnoreCase))
        {
            return Commander;
        }

        if (string.Equals(e.Agent, Watney, StringComparison.OrdinalIgnoreCase) || string.Equals(e.Actor, Watney, StringComparison.OrdinalIgnoreCase))
        {
            return Watney;
        }

        return e.Agent ?? e.Actor ?? "someone";
    }

    private static TickerEvent? ReadEvent(JsonElement row)
    {
        var kind = Str(row, "kind");
        if (kind is null)
        {
            return null;
        }

        var detail = Child(row, "detail");
        return new TickerEvent(
            Long(row, "event_id") ?? Long(row, "id") ?? 0,
            Str(row, "agent"),
            Str(row, "actor"),
            kind,
            Str(row, "feature"),
            Str(row, "recorded_at") ?? "",
            Str(row, "message"),
            detail is JsonElement d ? Long(d, "replaces_event_id") : null,
            detail is JsonElement r ? Bool(r, "refused") : null,
            detail is JsonElement a ? Str(a, "action") : null,
            detail is JsonElement b ? Str(b, "actor") : null)
        {
            Event = detail is JsonElement v ? Str(v, "event") : null,
            Status = detail is JsonElement s ? Str(s, "status") : null,
            Results = detail is JsonElement t ? [.. Objects(t, "results").Select(r => Str(r, "result")).OfType<string>()] : [],
        };
    }
}
