using System.Text.Json.Nodes;
using MarsTown.Scene;

namespace MarsTown.Game.Desk;

/// <summary>
/// The words of the list panel, kept from the approved desk images (desk-open-list, desk-confirmation, desk-empty):
/// list headers, item lines, the actions a kind allows, the answer hint and "Nothing is waiting". All text from the
/// desk JSON is drawn as text (FR-012).
/// </summary>
public static class DeskTexts
{
    public const string NothingWaiting = "Nothing is waiting.";
    public const string AnswerHint = "Answer with: marstown act answer-question";

    /// <summary>The note of an item that needs the developer's decision (014 Scrooge's findings); such an item is marked "!".</summary>
    public const string NeedsDecision = "needs a decision";

    /// <summary>List titles for kinds whose JSON label is a short count or title (014: "Xavier: 2"); others use the label.</summary>
    private static readonly Dictionary<string, string> ListTitles = new(StringComparer.Ordinal)
    {
        ["scrooge-finding"] = "Scrooge findings",
        ["xavier-suggestion"] = "Xavier suggestions",
    };

    /// <summary>"Draft specs awaiting Planned (2)": the list's title and its count.</summary>
    public static string Header(string kind, string? label, int count) =>
        $"{ListTitles.GetValueOrDefault(kind) ?? label ?? kind} ({count})";

    /// <summary>The commander's actions on a selected item of <paramref name="kind"/>: verb (for the click) and label.</summary>
    public static IReadOnlyList<(string Verb, string Label)> Buttons(string kind) => kind switch
    {
        "draft-spec" => [("mark-planned", "Mark Planned")],
        "merge" => [("approve", "Approve"), ("reject", "Reject"), ("defer", "Defer")],
        _ => [],
    };

    /// <summary>The lines of one item, at most <paramref name="width"/> pixels wide: subject, who and when, its note, and when selected its full text.</summary>
    public static IReadOnlyList<(string Part, string Text, Rgba Color)> ItemLines(JsonObject item, bool selected, string kind, int width)
    {
        ArgumentNullException.ThrowIfNull(item);
        var raisedAt = Time(Str(item, "raised_at"));
        var meta = $"raised by {Str(item, "raised_by")}" + (raisedAt is null ? string.Empty : $" - {raisedAt}");
        if ((bool?)item["deferred"] == true)
        {
            meta = "DEFERRED - " + meta;
        }

        var note = Str(item, "note");
        var subject = (note == NeedsDecision ? "! " : string.Empty) + (Str(item, "subject") ?? string.Empty);
        List<(string, string, Rgba)> lines =
        [
            ("item_subject", Fit(subject, width), Palette.LabelText),
            ("item_meta", Fit(meta, width), Palette.Hologram),
        ];
        if (note is not null)
        {
            lines.Add(("item_note", Fit("Note: " + note, width), Palette.Stale));
        }

        if (selected)
        {
            lines.AddRange(Wrap(Str(item, "text") ?? string.Empty, width).Select(l => ("item_full_text", l, Palette.Caption)));
            if (kind == "question")
            {
                lines.Add(("item_hint", AnswerHint, Palette.LabelText));
            }
        }

        return lines;
    }

    /// <summary>"2026-12-16T09:00:00.000Z" as "2026-12-16 09:00"; null stays null.</summary>
    private static string? Time(string? iso) =>
        iso is { Length: >= 16 } && iso[10] == 'T' ? $"{iso[..10]} {iso[11..16]}" : iso;

    /// <summary>One line of at most <paramref name="width"/> pixels, cut with "..." when longer.</summary>
    public static string Fit(string text, int width)
    {
        ArgumentNullException.ThrowIfNull(text);
        var max = width / BitmapFont.Advance;
        if (max <= 0)
        {
            return string.Empty;
        }

        var line = text.ReplaceLineEndings(" ");
        if (line.Length <= max)
        {
            return line;
        }

        return max <= 3 ? line[..max] : string.Concat(line.AsSpan(0, max - 3), "...");
    }

    /// <summary>Word-wrapped lines of at most <paramref name="width"/> pixels; a word longer than a line is cut.</summary>
    public static List<string> Wrap(string text, int width)
    {
        ArgumentNullException.ThrowIfNull(text);
        var max = Math.Max(1, width / BitmapFont.Advance);
        var lines = new List<string>();
        var current = string.Empty;
        foreach (var word in text.ReplaceLineEndings(" ").Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var rest = word;
            while (rest.Length > max)
            {
                if (current.Length > 0)
                {
                    lines.Add(current);
                    current = string.Empty;
                }

                lines.Add(rest[..max]);
                rest = rest[max..];
            }

            if (current.Length == 0)
            {
                current = rest;
            }
            else if (current.Length + 1 + rest.Length <= max)
            {
                current += " " + rest;
            }
            else
            {
                lines.Add(current);
                current = rest;
            }
        }

        if (current.Length > 0)
        {
            lines.Add(current);
        }

        return lines;
    }

    internal static string? Str(JsonObject o, string key) => o[key] is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;
}
