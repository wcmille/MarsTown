using System.Globalization;
using System.Text.Json.Nodes;
using MarsTown.Scene;

namespace MarsTown.Game.Desk;

/// <summary>What the developer has open on the list panel; the panel keeps nothing else (FR-010).</summary>
/// <param name="OpenKind">The kind whose list is open; null opens the first kind that has items.</param>
/// <param name="SelectedRef">The item of the open list shown in full with its buttons; null for none.</param>
/// <param name="Confirmation">The confirmation question of a pending action (<c>needs_confirmation</c> reason); null for none.</param>
public sealed record BeaconPanelState(string? OpenKind = null, string? SelectedRef = null, string? Confirmation = null);

/// <summary>
/// The list panel (006 US6, FR-018, D1; beacons.png panels 4 and 5): an overlay centered over the dimmed map, drawn in
/// window pixels from the desk JSON and the panel state only. A strip at the top repeats every beacon with its shape
/// and count and boxes the open kind; below it the open list with the desk's texts (<see cref="DeskTexts"/>), the
/// selected item's action buttons and the confirmation that names what will change. State is never color alone: the
/// open kind is boxed, a deferred item has a dashed outline and the word DEFERRED, a decision finding a "!".
/// </summary>
public static class BeaconPanel
{
    private const string Kind = "panel";
    private const int MaxWidth = 760;
    private const int MaxHeight = 560;
    private const int Margin = 20;
    private const int Pad = 8;
    private const int Inset = 24;
    private const int LineHeight = 12;
    private const int ButtonRow = 30;
    private const int StripPitch = 46;
    private const int StripRadius = 12;
    private static readonly Rgba Dim = new(0x00, 0x00, 0x00, 0xa0);

    /// <summary>The panel for <paramref name="desk"/> and <paramref name="state"/>; the selected item's buttons are the actions its kind declares in <paramref name="kinds"/>.</summary>
    public static Scene.Scene Build(JsonNode desk, BeaconPanelState state, SceneSize size, BeaconKinds kinds)
    {
        ArgumentNullException.ThrowIfNull(desk);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(kinds);
        var beacons = BeaconsOf(desk);
        var open = Open(beacons, state);
        var draw = new Draw();
        draw.Rect("panel:dim", "dim", 0, 0, size.Width, size.Height, Fill.Solid, Dim, Dim);
        var box = Box(size);
        draw.Rect("panel:box", "panel_box", box.Left, box.Top, box.Width, box.Height, Fill.Solid, Palette.Background, Palette.LabelBorder);
        Strip(draw, box, beacons, open);
        Close(draw, box);
        draw.Line("panel:box", "divider", new Point2(box.Left + Pad, box.Top + 58), new Point2(box.Right - Pad, box.Top + 58), Palette.LabelBorder);

        var y = Notes(draw, box, desk["notes"]?.AsArray().Select(n => (string?)n).OfType<string>().ToList() ?? []);
        if (open is null)
        {
            draw.Text("panel:box", "nothing_waiting", DeskTexts.NothingWaiting, new Point2(box.Left + Inset, y), 2, Palette.LabelText);
        }
        else
        {
            List(draw, box, y, open, state.SelectedRef, kinds);
        }

        if (state.Confirmation is { } question)
        {
            Dialog(draw, box, question);
        }

        return new Scene.Scene(size.Width, size.Height, [.. draw.Items], null);
    }

    /// <summary>The panel's box: centered, at most 760 by 560, 20 pixels inside the window.</summary>
    public static Bounds Box(SceneSize size) =>
        size.Centered(Math.Min(MaxWidth, size.Width - (2 * Margin)), Math.Min(MaxHeight, size.Height - (2 * Margin)));

    /// <summary>The kind whose list the panel shows: <see cref="BeaconPanelState.OpenKind"/> when the desk has it, else the first kind; null for none.</summary>
    public static string? OpenKind(JsonNode desk, BeaconPanelState state)
    {
        ArgumentNullException.ThrowIfNull(desk);
        ArgumentNullException.ThrowIfNull(state);
        return Open(BeaconsOf(desk), state) is { } open ? DeskTexts.Str(open, "kind") : null;
    }

    private static List<JsonObject> BeaconsOf(JsonNode desk) => desk["beacons"]?.AsArray().OfType<JsonObject>().ToList() ?? [];

    private static JsonObject? Open(List<JsonObject> beacons, BeaconPanelState state) =>
        beacons.FirstOrDefault(b => DeskTexts.Str(b, "kind") == state.OpenKind) ?? beacons.FirstOrDefault();

    private static void Strip(Draw draw, Bounds box, List<JsonObject> beacons, JsonObject? open)
    {
        var y = box.Top + 30;
        var x = box.Left + Inset + StripRadius;
        foreach (var beacon in beacons)
        {
            var kind = DeskTexts.Str(beacon, "kind") ?? string.Empty;
            var count = (int?)beacon["count"] ?? 0;
            var look = BeaconLook.Of(kind);
            var rx = Math.Max(StripRadius, look.HalfWidth(count) - 2);
            var center = new Point2(x + rx - StripRadius, y);
            var target = new PanelTarget.Strip(kind);
            var id = target.Id;
            if (ReferenceEquals(beacon, open))
            {
                draw.Rect(id, "strip_selected", center.X - rx - 5, y - StripRadius - 5, (2 * rx) + 10, (2 * StripRadius) + 10, Fill.Outline, Palette.LabelText, Palette.LabelText);
            }

            draw.Polygon(id, target.Part, look.Outline(center, rx, StripRadius), Fill.Solid, look.Color, Palette.Edge);
            var text = count.ToString(CultureInfo.InvariantCulture);
            var (width, height) = BitmapFont.Measure(text, 1);
            draw.Text(id, "strip_count", text, new Point2(center.X - (width / 2), y - (height / 2) + look.CountDrop(StripRadius)), 1, Palette.Background);
            x += StripPitch + (2 * (rx - StripRadius));
        }

        if (beacons.Count > 0)
        {
            draw.Text("panel:box", "strip_caption", "waiting on you", new Point2(x, y - 3), 1, Palette.Hologram);
        }
    }

    private static void Close(Draw draw, Bounds box)
    {
        const int side = 20;
        var left = box.Right - Pad - side;
        var top = box.Top + Pad;
        var close = new PanelTarget.Close();
        draw.Rect(close.Id, close.Part, left, top, side, side, Fill.Solid, Palette.Background, Palette.LabelBorder);
        var (width, height) = BitmapFont.Measure("x", 1);
        draw.Text(close.Id, "close_mark", "x", new Point2(left + ((side - width) / 2), top + ((side - height) / 2)), 1, Palette.LabelText);
    }

    /// <summary>What the desk cannot show (a missing store), each line marked "!"; returns where the list starts.</summary>
    private static int Notes(Draw draw, Bounds box, List<string> notes)
    {
        var y = box.Top + 70;
        foreach (var note in notes)
        {
            draw.Text("panel:notes", "note_mark", "!", new Point2(box.Left + Inset, y), 1, Palette.Stale);
            foreach (var line in DeskTexts.Wrap(note, box.Width - (2 * Inset) - 12))
            {
                draw.Text("panel:notes", "note", line, new Point2(box.Left + Inset + 12, y), 1, Palette.Stale);
                y += LineHeight;
            }

            y += 4;
        }

        return y;
    }

    private static void List(Draw draw, Bounds box, int top, JsonObject beacon, string? selected, BeaconKinds kinds)
    {
        var kind = DeskTexts.Str(beacon, "kind") ?? string.Empty;
        var left = box.Left + Inset;
        var width = box.Width - (2 * Inset);
        draw.Text("panel:list", "list_header", DeskTexts.Header(kind, DeskTexts.Str(beacon, "label"), (int?)beacon["count"] ?? 0), new Point2(left, top), 2, Palette.LabelText);
        var y = top + 30;
        var items = beacon["items"]?.AsArray().OfType<JsonObject>().ToList() ?? [];
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var itemRef = DeskTexts.Str(item, "ref");
            var isSelected = itemRef is not null && itemRef == selected;
            var lines = DeskTexts.ItemLines(item, isSelected, kind, width - (2 * Pad));
            var buttons = isSelected ? kinds.ActionsOf(kind) : [];
            var height = (lines.Count * LineHeight) + (2 * Pad) + (buttons.Count > 0 ? ButtonRow : 0);
            if (y + height > box.Bottom - Pad)
            {
                draw.Text("panel:list", "list_more", $"... and {(items.Count - i).ToString(CultureInfo.InvariantCulture)} more", new Point2(left, y), 1, Palette.LabelText);
                return;
            }

            var target = new PanelTarget.Item(itemRef);
            var id = target.Id;
            var deferred = (bool?)item["deferred"] == true;
            draw.Rect(id, target.Part, left, y, width, height, Fill.Solid, Palette.LabelBox, deferred ? Palette.InProgress : Palette.LabelBorder, deferred);
            var ty = y + Pad;
            foreach (var (part, text, color) in lines)
            {
                draw.Text(id, part, text, new Point2(left + Pad, ty), 1, color);
                ty += LineHeight;
            }

            var bx = left + Pad;
            foreach (var (verb, label, _) in buttons)
            {
                var buttonWidth = BitmapFont.Measure(label, 1).Width + 20;
                var button = new PanelTarget.Button(verb, itemRef);
                draw.Rect(button.Id, button.Part, bx, ty + 4, buttonWidth, 22, Fill.Solid, Palette.Background, Palette.InProgress);
                draw.TextCentered(button.Id, "item_button", label, bx + (buttonWidth / 2), ty + 11, 1, Palette.LabelText);
                bx += buttonWidth + Pad;
            }

            y += height + Pad;
        }
    }

    /// <summary>The confirmation at the bottom of the panel: the question, then Confirm and Cancel (FR-009).</summary>
    private static void Dialog(Draw draw, Bounds box, string question)
    {
        var width = box.Width - (2 * Inset);
        var lines = DeskTexts.Wrap(question, width - 260);
        var height = Math.Max(48, 24 + (lines.Count * LineHeight));
        var left = box.Left + Inset;
        var top = box.Bottom - Inset - height;
        draw.Rect("dialog", "dialog_box", left, top, width, height, Fill.Solid, Palette.LabelBox, Palette.InProgress, dashed: true);
        var y = top + 12;
        foreach (var line in lines)
        {
            draw.Text("dialog", "dialog_text", line, new Point2(left + 12, y), 1, Palette.Caption);
            y += LineHeight;
        }

        var buttonTop = top + ((height - 26) / 2);
        Button(draw, new PanelTarget.Confirm(), "Confirm", left + width - 228, buttonTop, Palette.InProgress);
        Button(draw, new PanelTarget.Cancel(), "Cancel", left + width - 116, buttonTop, Palette.LabelBorder);
    }

    private static void Button(Draw draw, PanelTarget target, string text, int left, int top, Rgba border)
    {
        draw.Rect(target.Id, target.Part, left, top, 100, 26, Fill.Solid, Palette.LabelBox, border);
        draw.TextCentered(target.Id, "dialog_button", text, left + 50, top + 9, 1, Palette.LabelText);
    }

    /// <summary>Collects primitives in painter's order.</summary>
    private sealed class Draw
    {
        public List<Primitive> Items { get; } = [];

        public void Polygon(string id, string part, IEnumerable<Point2> points, Fill fill, Rgba color, Rgba outline, bool dashed = false) =>
            Items.Add(new PolygonPrimitive(id, Kind, part, [.. points], fill, color, outline, dashed));

        public void Rect(string id, string part, int x, int y, int width, int height, Fill fill, Rgba color, Rgba outline, bool dashed = false) =>
            Polygon(id, part, [new(x, y), new(x + width, y), new(x + width, y + height), new(x, y + height)], fill, color, outline, dashed);

        public void Line(string id, string part, Point2 from, Point2 to, Rgba color) =>
            Items.Add(new LinePrimitive(id, Kind, part, from, to, color, false, false));

        public void Text(string id, string part, string text, Point2 at, int scale, Rgba color) =>
            Items.Add(new TextPrimitive(id, Kind, part, text, at, scale, color));

        public void TextCentered(string id, string part, string text, int centerX, int top, int scale, Rgba color) =>
            Text(id, part, text, new Point2(centerX - (BitmapFont.Measure(text, scale).Width / 2), top), scale, color);
    }
}
