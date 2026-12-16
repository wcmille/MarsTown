using System.Text.Json.Nodes;
using MarsTown.Scene;

namespace MarsTown.Game.Desk;

/// <summary>What the developer has open on the desk panel; the panel keeps nothing else (FR-010).</summary>
/// <param name="OpenKind">The beacon whose list is open; null opens the first.</param>
/// <param name="SelectedRef">The item of the open list shown in full; null for none.</param>
/// <param name="Confirmation">The confirmation question of a pending action (<c>needs_confirmation</c> reason); null for none.</param>
public sealed record DeskPanelState(string? OpenKind = null, string? SelectedRef = null, string? Confirmation = null);

/// <summary>
/// Draws the colony center desk (approved board docs/mockups/2026-12-16/desk.png) from the desk JSON only
/// (contracts/desk-actions.md) and the panel state: beacons as shapes drawn by code, one shape per kind, with the
/// count as text; the open list; notes; the confirmation dialog. State is never shown by color alone (004 FR-016):
/// counts and marks are text, a deferred item also has a dashed outline. All text from the JSON is drawn as text.
/// </summary>
public static class DeskPanel
{
    public const string NothingWaiting = "Nothing is waiting.";

    /// <summary>The width in pixels of the list column; full texts wrap to it.</summary>
    public const int ListWidth = 576;

    private const int ListLeft = 664;
    private const int ListTop = 80;
    private const int ListBottom = 700;
    private const int Pad = 8;
    private const int LineHeight = 12;
    private const int BeaconY = 170;
    private const int BeaconRadius = 22;
    private const int BeaconPitch = 130;
    private const int LeftCenter = 320;
    private const int DeskTop = 290;
    private const int ButtonRow = 30;
    private const string AnswerHint = "Answer with: marstown act answer-question";

    private static readonly Dictionary<string, string> ShortLabels = new(StringComparer.Ordinal)
    {
        ["draft-spec"] = "Draft specs",
        ["question"] = "Question",
        ["merge"] = "Merge decision",
        ["scrooge-finding"] = "Scrooge findings",
        ["xavier-suggestion"] = "Xavier suggestions",
    };

    /// <summary>List titles for kinds whose JSON label is a short count or title (014: "Xavier: 2"); others use the label.</summary>
    private static readonly Dictionary<string, string> ListTitles = new(StringComparer.Ordinal)
    {
        ["scrooge-finding"] = "Scrooge findings awaiting a decision",
        ["xavier-suggestion"] = "Xavier suggestions",
    };

    public static Scene.Scene Build(JsonNode desk, DeskPanelState state)
    {
        ArgumentNullException.ThrowIfNull(desk);
        ArgumentNullException.ThrowIfNull(state);
        var beacons = desk["beacons"]?.AsArray().OfType<JsonObject>().ToList() ?? [];
        var draw = new Draw();
        draw.Rect("panel", "background", 0, 0, SceneBuilder.Width, SceneBuilder.Height, Fill.Solid, Palette.Background, Palette.Background);
        Header(draw, beacons);
        var open = beacons.FirstOrDefault(b => Str(b, "kind") == state.OpenKind) ?? beacons.FirstOrDefault();
        Beacons(draw, beacons, open);
        DeskSlab(draw);
        Notes(draw, desk["notes"]?.AsArray().Select(n => (string?)n).OfType<string>().ToList() ?? []);
        if (open is not null)
        {
            List(draw, open, state.SelectedRef);
        }

        if (state.Confirmation is { } question)
        {
            Dialog(draw, question);
        }

        return new Scene.Scene(SceneBuilder.Width, SceneBuilder.Height, [.. draw.Items], null);
    }

    private static void Header(Draw draw, List<JsonObject> beacons)
    {
        draw.Text("panel", "title", "Colony center desk", new Point2(24, 20), 3, Palette.Cutaway);
        var waiting = beacons.Sum(b => (int?)b["count"] ?? 0);
        var line = waiting == 0 ? NothingWaiting : waiting == 1 ? "1 item waiting" : $"{waiting} items waiting";
        draw.Text("panel", "subtitle", line, new Point2(24, 52), 1, Palette.LabelText);
    }

    private static void Beacons(Draw draw, List<JsonObject> beacons, JsonObject? open)
    {
        for (var i = 0; i < beacons.Count; i++)
        {
            var kind = Str(beacons[i], "kind") ?? string.Empty;
            var id = $"beacon:{kind}";
            var center = new Point2(LeftCenter + (int)Math.Round((i - ((beacons.Count - 1) / 2.0)) * BeaconPitch), BeaconY);
            var (points, color) = Shape(kind, center);
            var label = ShortLabels.GetValueOrDefault(kind) ?? Str(beacons[i], "label") ?? kind;
            draw.TextCentered(id, "beacon_label", label, center.X, center.Y - BeaconRadius - 18, 1, Palette.LabelText);
            draw.Polygon(id, "beacon", points, Fill.Solid, color, Palette.Edge);
            draw.TextCentered(id, "beacon_count", ((int?)beacons[i]["count"] ?? 0).ToString(System.Globalization.CultureInfo.InvariantCulture), center.X, center.Y - 7, 2, Palette.Background);
            draw.Line(id, "beacon_stem", new Point2(center.X, center.Y + BeaconRadius + 4), new Point2(center.X, DeskTop), color, dashed: true);
            if (ReferenceEquals(beacons[i], open))
            {
                draw.Line(id, "beacon_open", new Point2(center.X - BeaconRadius, center.Y + BeaconRadius + 8), new Point2(center.X + BeaconRadius, center.Y + BeaconRadius + 8), Palette.LabelText);
            }
        }
    }

    /// <summary>
    /// A diamond for Draft specs, a circle for questions, a hexagon for merges, a triangle for Scrooge's findings and a
    /// pentagon for Xavier's suggestions (014, workplaces.png panel 4), a square for later kinds.
    /// </summary>
    private static (Point2[] Points, Rgba Color) Shape(string kind, Point2 c)
    {
        const int r = BeaconRadius;
        return kind switch
        {
            "draft-spec" => ([new(c.X, c.Y - r), new(c.X + r, c.Y), new(c.X, c.Y + r), new(c.X - r, c.Y)], Palette.InProgress),
            "question" => (Circle(c, r - 2), Palette.Hologram),
            "merge" => (Hexagon(c, r), Palette.Done),
            "scrooge-finding" => ([new(c.X, c.Y - r), new(c.X + r, c.Y + r - 4), new(c.X - r, c.Y + r - 4)], Palette.Cutaway),
            "xavier-suggestion" => (Pentagon(c, r), Palette.Agent("Xavier", 0)),
            _ => ([new(c.X - r + 4, c.Y - r + 4), new(c.X + r - 4, c.Y - r + 4), new(c.X + r - 4, c.Y + r - 4), new(c.X - r + 4, c.Y + r - 4)], Palette.LabelBorder),
        };
    }

    private static Point2[] Circle(Point2 c, int r) =>
        [.. Enumerable.Range(0, 16).Select(k => new Point2(c.X + (int)Math.Round(r * Math.Cos(2 * Math.PI * k / 16)), c.Y + (int)Math.Round(r * Math.Sin(2 * Math.PI * k / 16))))];

    private static Point2[] Pentagon(Point2 c, int r) =>
        [.. Enumerable.Range(0, 5).Select(k => new Point2(c.X + (int)Math.Round(r * Math.Cos((2 * Math.PI * k / 5) - (Math.PI / 2))), c.Y + (int)Math.Round(r * Math.Sin((2 * Math.PI * k / 5) - (Math.PI / 2)))))];

    private static Point2[] Hexagon(Point2 c, int r) =>
        [.. Enumerable.Range(0, 6).Select(k => new Point2(c.X + (int)Math.Round(r * Math.Cos((Math.PI * k / 3) + (Math.PI / 6))), c.Y + (int)Math.Round(r * Math.Sin((Math.PI * k / 3) + (Math.PI / 6)))))];

    private static void DeskSlab(Draw draw)
    {
        draw.Rect("desk", "desk_top", LeftCenter - 220, DeskTop, 440, 28, Fill.Solid, Palette.Plaza, Palette.Edge);
        draw.Rect("desk", "desk_front", LeftCenter - 220, DeskTop + 28, 440, 14, Fill.Solid, Palette.Shade(Palette.Plaza, 70), Palette.Edge);
        draw.TextCentered("desk", "desk_label", "Colony center - the developer's desk", LeftCenter, DeskTop + 52, 1, Palette.Caption);
    }

    private static void Notes(Draw draw, List<string> notes)
    {
        var y = DeskTop + 84;
        foreach (var note in notes)
        {
            draw.Text("notes", "note_mark", "!", new Point2(LeftCenter - 280, y), 1, Palette.Stale);
            foreach (var line in Wrap(note, 548))
            {
                draw.Text("notes", "note", line, new Point2(LeftCenter - 268, y), 1, Palette.Stale);
                y += LineHeight;
            }
        }
    }

    private static void List(Draw draw, JsonObject beacon, string? selected)
    {
        var header = $"{ListTitles.GetValueOrDefault(Str(beacon, "kind") ?? string.Empty) ?? Str(beacon, "label")} ({(int?)beacon["count"] ?? 0})";
        draw.Text("list", "list_header", header, new Point2(ListLeft, ListTop), 2, Palette.LabelText);
        var y = ListTop + 30;
        var kind = Str(beacon, "kind") ?? string.Empty;
        var items = beacon["items"]?.AsArray().OfType<JsonObject>().ToList() ?? [];
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var isSelected = Str(item, "ref") == selected;
            var lines = ItemLines(item, isSelected, kind);
            var buttons = isSelected ? Buttons(kind) : [];
            var height = (lines.Count * LineHeight) + (2 * Pad) + (buttons.Count > 0 ? ButtonRow : 0);
            if (y + height > ListBottom)
            {
                draw.Text("list", "list_more", $"... and {items.Count - i} more", new Point2(ListLeft, y), 1, Palette.LabelText);
                return;
            }

            var id = $"item:{Str(item, "ref")}";
            var deferred = (bool?)item["deferred"] == true;
            draw.Rect(id, "item_box", ListLeft - Pad, y, ListWidth + (2 * Pad), height, Fill.Solid, Palette.LabelBox, deferred ? Palette.InProgress : Palette.LabelBorder, deferred);
            var ty = y + Pad;
            foreach (var (part, text, color) in lines)
            {
                draw.Text(id, part, text, new Point2(ListLeft, ty), 1, color);
                ty += LineHeight;
            }

            var bx = ListLeft;
            foreach (var (verb, label) in buttons)
            {
                var width = BitmapFont.Measure(label, 1).Width + 20;
                var buttonId = $"action:{verb}:{Str(item, "ref")}";
                draw.Rect(buttonId, "item_button_box", bx, ty + 4, width, 22, Fill.Solid, Palette.Background, Palette.InProgress);
                draw.TextCentered(buttonId, "item_button", label, bx + (width / 2), ty + 11, 1, Palette.LabelText);
                bx += width + Pad;
            }

            y += height + Pad;
        }
    }

    /// <summary>The commander's actions on a selected item of <paramref name="kind"/>: verb (for the click) and label.</summary>
    private static List<(string Verb, string Label)> Buttons(string kind) => kind switch
    {
        "draft-spec" => [("mark-planned", "Mark Planned")],
        "merge" => [("approve", "Approve"), ("reject", "Reject"), ("defer", "Defer")],
        _ => [],
    };

    private static List<(string Part, string Text, Rgba Color)> ItemLines(JsonObject item, bool selected, string kind)
    {
        var raisedAt = Time(Str(item, "raised_at"));
        var meta = $"raised by {Str(item, "raised_by")}" + (raisedAt is null ? string.Empty : $" - {raisedAt}");
        if ((bool?)item["deferred"] == true)
        {
            meta = "DEFERRED - " + meta;
        }

        List<(string, string, Rgba)> lines =
        [
            ("item_subject", Fit(Str(item, "subject") ?? string.Empty), Palette.LabelText),
            ("item_meta", Fit(meta), Palette.Hologram),
        ];
        if (Str(item, "note") is { } note)
        {
            lines.Add(("item_note", Fit("Note: " + note), Palette.Stale));
        }

        if (selected)
        {
            lines.AddRange(Wrap(Str(item, "text") ?? string.Empty, ListWidth).Select(l => ("item_full_text", l, Palette.Caption)));
            if (kind == "question")
            {
                lines.Add(("item_hint", AnswerHint, Palette.LabelText));
            }
        }

        return lines;
    }

    private static void Dialog(Draw draw, string question)
    {
        var lines = Wrap(question, 560);
        var height = 72 + (lines.Count * LineHeight);
        var top = 400;
        draw.Rect("dialog", "dialog_box", 340, top, 600, height, Fill.Solid, Palette.LabelBox, Palette.InProgress, dashed: true);
        var y = top + 16;
        foreach (var line in lines)
        {
            draw.Text("dialog", "dialog_text", line, new Point2(360, y), 1, Palette.Caption);
            y += LineHeight;
        }

        Button(draw, "dialog:confirm", "Confirm", 680, top + height - 40, Palette.InProgress);
        Button(draw, "dialog:cancel", "Cancel", 820, top + height - 40, Palette.LabelBorder);
    }

    private static void Button(Draw draw, string id, string text, int left, int top, Rgba border)
    {
        draw.Rect(id, "dialog_button_box", left, top, 100, 26, Fill.Solid, Palette.LabelBox, border);
        draw.TextCentered(id, "dialog_button", text, left + 50, top + 9, 1, Palette.LabelText);
    }

    /// <summary>"2026-12-16T09:00:00.000Z" as "2026-12-16 09:00"; null stays null.</summary>
    private static string? Time(string? iso) =>
        iso is { Length: >= 16 } && iso[10] == 'T' ? $"{iso[..10]} {iso[11..16]}" : iso;

    /// <summary>One line that fits the list column, cut with "..." when longer.</summary>
    private static string Fit(string text)
    {
        var max = ListWidth / BitmapFont.Advance;
        var line = text.ReplaceLineEndings(" ");
        return line.Length <= max ? line : string.Concat(line.AsSpan(0, max - 3), "...");
    }

    /// <summary>Word-wrapped lines of at most <paramref name="width"/> pixels; a word longer than a line is cut.</summary>
    internal static List<string> Wrap(string text, int width)
    {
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

    private static string? Str(JsonObject o, string key) => o[key] is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    /// <summary>Collects primitives in painter's order.</summary>
    private sealed class Draw
    {
        public List<Primitive> Items { get; } = [];

        public void Polygon(string id, string part, IEnumerable<Point2> points, Fill fill, Rgba color, Rgba outline, bool dashed = false) =>
            Items.Add(new PolygonPrimitive(id, "desk", part, [.. points], fill, color, outline, dashed));

        public void Rect(string id, string part, int x, int y, int width, int height, Fill fill, Rgba color, Rgba outline, bool dashed = false) =>
            Polygon(id, part, [new(x, y), new(x + width, y), new(x + width, y + height), new(x, y + height)], fill, color, outline, dashed);

        public void Line(string id, string part, Point2 from, Point2 to, Rgba color, bool dashed = false) =>
            Items.Add(new LinePrimitive(id, "desk", part, from, to, color, dashed, false));

        public void Text(string id, string part, string text, Point2 at, int scale, Rgba color) =>
            Items.Add(new TextPrimitive(id, "desk", part, text, at, scale, color));

        public void TextCentered(string id, string part, string text, int centerX, int top, int scale, Rgba color) =>
            Text(id, part, text, new Point2(centerX - (BitmapFont.Measure(text, scale).Width / 2), top), scale, color);
    }
}
