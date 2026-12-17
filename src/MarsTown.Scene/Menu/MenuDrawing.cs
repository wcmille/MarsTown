using System.Globalization;

namespace MarsTown.Scene.Menu;

/// <summary>Collects menu primitives in painter's order; every primitive has the kind <see cref="MenuLayout.Kind"/>.</summary>
internal sealed class MenuDraw
{
    public List<Primitive> Items { get; } = [];

    public void Rect(string id, string part, Bounds b, Fill fill, Rgba color, Rgba outline, bool dashed = false) =>
        Polygon(id, part, Shapes.Rect(b.Left, b.Top, b.Width, b.Height), fill, color, outline, dashed);

    public void Polygon(string id, string part, IEnumerable<Point2> points, Fill fill, Rgba color, Rgba outline, bool dashed = false) =>
        Items.Add(new PolygonPrimitive(id, MenuLayout.Kind, part, [.. points], fill, color, outline, dashed));

    public void Text(string id, string part, string text, Point2 at, int scale, Rgba color) =>
        Items.Add(new TextPrimitive(id, MenuLayout.Kind, part, text, at, scale, color));

    /// <summary>Text cut to <paramref name="width"/> pixels, ending in "..." when longer.</summary>
    public static string Fit(string text, int width, int scale = 1) =>
        BitmapFont.Measure(text, scale).Width <= width ? text : Layout.Shorten(text, Math.Max(3, (width / scale) / BitmapFont.Advance)).Text;
}

/// <summary>The menu colors: the scene's palette, plus a selected-row fill and the dim backdrop.</summary>
internal static class MenuColors
{
    public static readonly Rgba Backdrop = new(0x00, 0x00, 0x00, 0x80);
    public static readonly Rgba Box = Palette.Background;
    public static readonly Rgba Edge = Palette.LabelBorder;
    public static readonly Rgba Row = Palette.LabelBox;
    public static readonly Rgba SelectedRow = new(0x23, 0x2c, 0x48);
    public static readonly Rgba Text = Palette.LabelText;
    public static readonly Rgba Grey = Palette.Placeholder;
    public static readonly Rgba Accent = Palette.CoreLid;
    public static readonly Rgba Setup = Palette.InProgress;
}

/// <summary>
/// The menu button (016 FR-001 to FR-003, docs/style-guide/menu.md): a 68 px square at the left end of the ticker
/// strip with three bars; on hover the bars are heavier, a second border is drawn and the tooltip says "Projects".
/// </summary>
public static class MenuButtonDrawing
{
    public const string Id = "menu:button";
    public const string TooltipText = "Projects";
    private const int BarLength = 36;

    public static IReadOnlyList<Primitive> Draw(MenuState state, SceneSize size)
    {
        ArgumentNullException.ThrowIfNull(state);
        var draw = new MenuDraw();
        var box = MenuLayout.Button(size);
        draw.Rect(Id, "menu_button", box, Fill.Solid, Palette.TickerStrip, MenuColors.Edge);
        if (state.ButtonHover)
        {
            draw.Rect(Id, "menu_button_hover", new Bounds(box.Left + 4, box.Top + 4, box.Right - 4, box.Bottom - 4), Fill.Outline, MenuColors.Accent, MenuColors.Accent);
        }

        var thickness = state.ButtonHover ? 6 : 4;
        var left = box.Left + ((box.Width - BarLength) / 2);
        var middle = box.Top + (box.Height / 2);
        foreach (var offset in new[] { -12, 0, 12 })
        {
            var top = middle + offset - (thickness / 2);
            draw.Rect(Id, "menu_bar", new Bounds(left, top, left + BarLength, top + thickness), Fill.Solid, MenuColors.Text, MenuColors.Text);
        }

        return state.ButtonHover
            ? [.. draw.Items, .. Tooltip.Primitives(TooltipText, new Point2(box.Left + 4, box.Top - 30), size.Width)]
            : draw.Items;
    }
}

/// <summary>
/// The backdrop and the project dialog (016 FR-004 to FR-007, FR-021, docs/style-guide/menu.md): a 480 by 376 box
/// centered over a 50% black backdrop, the title and root, up to ten rows, the counts above and below, the message of
/// an empty list, "Current: path", the setup list of the Confirm mode, and OK and Cancel. Every state differs by a
/// mark, a word, a dashed edge or a border weight, not by color alone.
/// </summary>
public static class MenuDialogDrawing
{
    private const int LineHeight = 12;

    public static IReadOnlyList<Primitive> Draw(MenuState state, SceneSize size)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Mode == MenuMode.Closed)
        {
            return [];
        }

        var draw = new MenuDraw();
        var dialog = MenuLayout.Dialog(size);
        draw.Rect("menu:backdrop", "menu_backdrop", new Bounds(0, 0, size.Width, size.Height), Fill.Solid, MenuColors.Backdrop, MenuColors.Backdrop);
        draw.Rect("menu:dialog", "menu_dialog", dialog, Fill.Solid, MenuColors.Box, MenuColors.Edge);
        Title(draw, state, dialog);
        if (state.Mode == MenuMode.Confirm)
        {
            Confirm(draw, state, size);
        }
        else
        {
            List(draw, state, size);
        }

        Buttons(draw, state, size);
        return draw.Items;
    }

    private static void Title(MenuDraw draw, MenuState state, Bounds dialog)
    {
        const string title = "Projects";
        draw.Text("menu:dialog", "menu_title", title, new Point2(dialog.Left + MenuLayout.Inset, dialog.Top + 12), 2, MenuColors.Text);
        var rootLeft = dialog.Left + MenuLayout.Inset + BitmapFont.Measure(title, 2).Width + 12;
        var above = state.Mode == MenuMode.List ? Math.Clamp(state.Scroll, 0, Math.Max(0, state.Rows.Count - 1)) : 0;
        var moreText = above > 0 ? Count(above) + " more above" : null;
        var moreWidth = moreText is null ? 0 : BitmapFont.Measure(moreText, 1).Width + 12;
        draw.Text("menu:dialog", "menu_root", MenuDraw.Fit(state.Root, dialog.Right - MenuLayout.Inset - moreWidth - rootLeft), new Point2(rootLeft, dialog.Top + 18), 1, MenuColors.Grey);
        if (moreText is not null)
        {
            draw.Text("menu:scroll-up", "menu_more", moreText, new Point2(dialog.Right - MenuLayout.Inset - BitmapFont.Measure(moreText, 1).Width, dialog.Top + 18), 1, MenuColors.Text);
        }
    }

    private static void List(MenuDraw draw, MenuState state, SceneSize size)
    {
        var list = MenuLayout.List(size);
        if (state.Rows.Count == 0)
        {
            var message = MenuDraw.Fit(state.Message ?? string.Empty, list.Width);
            var width = BitmapFont.Measure(message, 1).Width;
            draw.Text("menu:dialog", "menu_message", message, new Point2(list.Left + ((list.Width - width) / 2), list.Top + ((list.Height - BitmapFont.GlyphHeight) / 2)), 1, MenuColors.Text);
        }

        var scroll = Math.Clamp(state.Scroll, 0, Math.Max(0, state.Rows.Count - 1));
        var shown = Math.Min(MenuLayout.VisibleRows, state.Rows.Count - scroll);
        for (var i = 0; i < shown; i++)
        {
            MenuRowDrawing.Draw(draw, state.Rows[scroll + i], scroll + i, scroll + i == state.Selected, MenuLayout.Row(size, i));
        }

        var dialog = MenuLayout.Dialog(size);
        var footerTop = dialog.Bottom - MenuLayout.FooterHeight;
        var below = state.Rows.Count - scroll - shown;
        if (below > 0)
        {
            draw.Text("menu:scroll-down", "menu_more", Count(below) + " more below", new Point2(dialog.Left + MenuLayout.Inset, footerTop + 12), 1, MenuColors.Text);
        }

        if (state.Current is { } current && !state.Rows.Any(r => r.IsCurrent))
        {
            var room = MenuLayout.Ok(size).Left - 12 - dialog.Left - MenuLayout.Inset;
            draw.Text("menu:dialog", "menu_current_path", MenuDraw.Fit("Current: " + current, room), new Point2(dialog.Left + MenuLayout.Inset, footerTop + 32), 1, MenuColors.Grey);
        }
    }

    private static void Confirm(MenuDraw draw, MenuState state, SceneSize size)
    {
        var list = MenuLayout.List(size);
        var name = state.Selected >= 0 && state.Selected < state.Rows.Count ? state.Rows[state.Selected].Name : string.Empty;
        var lines = new List<string> { "Setup needed for " + name, string.Empty };
        lines.AddRange(state.SetupItems);
        var fit = list.Height / LineHeight;
        if (lines.Count > fit)
        {
            var rest = lines.Count - fit + 1;
            lines = [.. lines.Take(fit - 1), "... and " + Count(rest) + " more"];
        }

        for (var i = 0; i < lines.Count; i++)
        {
            if (lines[i].Length > 0)
            {
                draw.Text("menu:dialog", "menu_setup_list", MenuDraw.Fit(lines[i], list.Width), new Point2(list.Left, list.Top + 4 + (i * LineHeight)), 1, i == 0 ? MenuColors.Accent : MenuColors.Text);
            }
        }

        var dialog = MenuLayout.Dialog(size);
        var room = MenuLayout.Ok(size).Left - 12 - dialog.Left - MenuLayout.Inset;
        draw.Text("menu:dialog", "menu_setup_note", MenuDraw.Fit("Nothing is committed.", room), new Point2(dialog.Left + MenuLayout.Inset, dialog.Bottom - MenuLayout.FooterHeight + 14), 1, MenuColors.Grey);
        draw.Text("menu:dialog", "menu_setup_note", MenuDraw.Fit("Cancel adds nothing.", room), new Point2(dialog.Left + MenuLayout.Inset, dialog.Bottom - MenuLayout.FooterHeight + 30), 1, MenuColors.Grey);
    }

    private static void Buttons(MenuDraw draw, MenuState state, SceneSize size)
    {
        Button(draw, "menu:ok", "menu_ok", "OK", MenuLayout.Ok(size), dashed: !state.OkEnabled, state.OkEnabled ? MenuColors.Text : MenuColors.Grey);
        Button(draw, "menu:cancel", "menu_cancel", "Cancel", MenuLayout.Cancel(size), dashed: false, MenuColors.Text);
    }

    private static void Button(MenuDraw draw, string id, string part, string text, Bounds box, bool dashed, Rgba textColor)
    {
        draw.Rect(id, part, box, Fill.Solid, MenuColors.Row, dashed ? MenuColors.Grey : MenuColors.Edge, dashed);
        var (width, height) = BitmapFont.Measure(text, 1);
        draw.Text(id, part + "_text", text, new Point2(box.Left + ((box.Width - width) / 2), box.Top + ((box.Height - height) / 2)), 1, textColor);
    }

    private static string Count(int n) => n.ToString(CultureInfo.InvariantCulture);
}

/// <summary>One row of the list: its box, the chevron and second border when selected, the setup icon, the name and the words at the right.</summary>
internal static class MenuRowDrawing
{
    private const int ChevronLeft = 6;
    private const int IconLeft = 20;
    private const int NameLeft = 38;
    private const int Pad = 8;
    private const int MarkerSide = 8;

    public static void Draw(MenuDraw draw, MenuRow row, int index, bool selected, Bounds box)
    {
        var id = "menu:row:" + index.ToString(CultureInfo.InvariantCulture);
        var greyed = row.State == MenuRowState.NoSpecs;
        selected &= !greyed;
        var textColor = greyed ? MenuColors.Grey : MenuColors.Text;
        var textTop = box.Top + ((box.Height - BitmapFont.GlyphHeight) / 2);
        draw.Rect(id, "menu_row", box, Fill.Solid, selected ? MenuColors.SelectedRow : MenuColors.Row, greyed ? MenuColors.Grey : MenuColors.Edge, dashed: greyed);
        if (selected)
        {
            draw.Rect(id, "menu_selected_border", new Bounds(box.Left + 1, box.Top + 1, box.Right - 1, box.Bottom - 1), Fill.Outline, MenuColors.Accent, MenuColors.Accent);
            var tip = new Point2(box.Left + ChevronLeft + 8, box.Top + (box.Height / 2));
            draw.Polygon(id, "menu_selected", [new(box.Left + ChevronLeft, tip.Y - 5), tip, new(box.Left + ChevronLeft, tip.Y + 5)], Fill.Solid, MenuColors.Accent, MenuColors.Accent);
        }

        if (row.State == MenuRowState.NeedsSetup)
        {
            SetupIcon(draw, id, new Point2(box.Left + IconLeft + 6, box.Top + (box.Height / 2)));
        }

        var right = Words(draw, id, row, box, textTop, textColor);
        var name = row.IsWorktree ? row.Name + " (worktree)" : row.Name;
        var nameLeft = box.Left + NameLeft;
        draw.Text(id, "menu_row_name", MenuDraw.Fit(name, right - Pad - nameLeft), new Point2(nameLeft, textTop), 1, textColor);
    }

    /// <summary>The words and the current marker at the right of the row, right to left; returns where they start.</summary>
    private static int Words(MenuDraw draw, string id, MenuRow row, Bounds box, int textTop, Rgba textColor)
    {
        var x = box.Right - Pad;
        if (row.IsCurrent)
        {
            x -= BitmapFont.Measure("current", 1).Width;
            draw.Text(id, "menu_current_word", "current", new Point2(x, textTop), 1, MenuColors.Accent);
            x -= MarkerSide + 4;
            draw.Rect(id, "menu_current", new Bounds(x, textTop - 1, x + MarkerSide, textTop - 1 + MarkerSide), Fill.Solid, MenuColors.Accent, MenuColors.Accent);
            x -= Pad;
        }

        var word = row.State switch
        {
            MenuRowState.NeedsSetup => "needs setup",
            MenuRowState.NoSpecs => "no specs yet",
            _ => null,
        };
        if (word is not null)
        {
            x -= BitmapFont.Measure(word, 1).Width;
            draw.Text(id, "menu_state_word", word, new Point2(x, textTop), 1, row.State == MenuRowState.NeedsSetup ? MenuColors.Setup : textColor);
        }

        return x;
    }

    /// <summary>The setup icon: an octagon outline with a square dot in its middle.</summary>
    private static void SetupIcon(MenuDraw draw, string id, Point2 center)
    {
        Point2[] octagon =
        [
            new(center.X - 3, center.Y - 7), new(center.X + 3, center.Y - 7), new(center.X + 7, center.Y - 3), new(center.X + 7, center.Y + 3),
            new(center.X + 3, center.Y + 7), new(center.X - 3, center.Y + 7), new(center.X - 7, center.Y + 3), new(center.X - 7, center.Y - 3),
        ];
        draw.Polygon(id, "menu_setup_icon", octagon, Fill.Outline, MenuColors.Setup, MenuColors.Setup);
        draw.Rect(id, "menu_setup_icon", new Bounds(center.X - 2, center.Y - 2, center.X + 2, center.Y + 2), Fill.Solid, MenuColors.Setup, MenuColors.Setup);
    }
}
