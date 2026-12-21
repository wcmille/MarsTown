using MarsTown.Projects.Discovery;
using MarsTown.Projects.Settings;
using MarsTown.Scene;
using MarsTown.Scene.Menu;

namespace MarsTown.Game.Menu;

/// <summary>
/// The project menu's state and its answers to input (016 contracts/menu-ui.md "Game"). The window forwards clicks
/// (already filtered as press and release at one place), double-clicks, keys, the wheel and the mouse position; this
/// class hit-tests them against <see cref="MenuLayout"/>'s rectangles, never the map's (research R3), and returns what
/// the window does. A row with no specs is never selected; OK on a project that needs setup, or one with anything
/// missing, shows the confirmation first (D2); a click outside the controls does nothing (D14).
/// </summary>
public sealed class ProjectMenuController(IProjectMenuSource source)
{
    private readonly IProjectMenuSource source = source ?? throw new ArgumentNullException(nameof(source));
    private IReadOnlyList<string> paths = [];

    public MenuState State { get; private set; } = MenuState.Closed(string.Empty);

    /// <summary>True while the dialog is open: the window gives it every input and the map none (FR-004).</summary>
    public bool IsOpen => State.Mode != MenuMode.Closed;

    /// <summary>Reads the list afresh and opens on the current project's row, or the first row that can be chosen.</summary>
    public MenuAction Open()
    {
        var listing = source.List();
        var projects = listing.Discovery.Projects.Where(p => !p.IsWorktree).ToList();
        paths = [.. projects.Select(p => p.Path)];
        var rows = projects.Select(p => new MenuRow(p.Name, RowState(p.Setup), p.IsWorktree, listing.Current is { } c && SamePath(c, p.Path))).ToList();
        var selected = rows.FindIndex(r => r.IsCurrent && r.State != MenuRowState.NoSpecs);
        if (selected < 0)
        {
            selected = rows.FindIndex(r => r.State != MenuRowState.NoSpecs);
        }

        var message = listing.Discovery.Problem is not null
            ? $"The projects folder {listing.Root} cannot be read."
            : rows.Count == 0 ? $"No git projects were found in {listing.Root}." : null;
        State = new MenuState(MenuMode.List, rows, selected, 0, listing.Current, listing.Root, message, [], selected >= 0, false);
        State = State with { Scroll = InView(selected) };
        return MenuAction.None;
    }

    public MenuAction Key(MenuKey key)
    {
        if (!IsOpen)
        {
            return key == MenuKey.F2 ? Open() : MenuAction.None;
        }

        return (State.Mode, key) switch
        {
            (_, MenuKey.Escape) => Close(null),
            (MenuMode.Confirm, MenuKey.Enter) => Confirmed(),
            (MenuMode.List, MenuKey.Enter) => Ok(),
            (MenuMode.List, _) => Move(key),
            _ => MenuAction.None,
        };
    }

    public MenuAction Click(Point2 at, SceneSize size)
    {
        if (!IsOpen)
        {
            return MenuLayout.Button(size).Contains(at) ? Open() : MenuAction.None;
        }

        if (MenuLayout.Ok(size).Contains(at))
        {
            return State.Mode == MenuMode.Confirm ? Confirmed() : Ok();
        }

        if (MenuLayout.Cancel(size).Contains(at))
        {
            return State.Mode == MenuMode.Confirm ? BackToList() : Close(null);
        }

        if (State.Mode == MenuMode.List && RowAt(at, size) is int row)
        {
            Select(row);
        }

        return MenuAction.None;
    }

    public MenuAction DoubleClick(Point2 at, SceneSize size)
    {
        if (State.Mode == MenuMode.List && RowAt(at, size) is int row && Selectable(row))
        {
            Select(row);
            return Ok();
        }

        return Click(at, size);
    }

    /// <summary>Wheel steps scroll the list (up is positive); the selection stays.</summary>
    public MenuAction Wheel(int steps)
    {
        if (State.Mode == MenuMode.List)
        {
            State = State with { Scroll = Math.Clamp(State.Scroll - steps, 0, MaxScroll) };
        }

        return MenuAction.None;
    }

    /// <summary>The mouse is at <paramref name="at"/>: the button shows its hover state while the menu is closed.</summary>
    public void Hover(Point2 at, SceneSize size)
    {
        var hover = !IsOpen && MenuLayout.Button(size).Contains(at);
        if (hover != State.ButtonHover)
        {
            State = State with { ButtonHover = hover };
        }
    }

    private static MenuRowState RowState(ProjectSetup setup) => setup switch
    {
        ProjectSetup.NeedsSetup => MenuRowState.NeedsSetup,
        ProjectSetup.NoSpecs => MenuRowState.NoSpecs,
        _ => MenuRowState.Ready,
    };

    private static bool SamePath(string a, string b) =>
        string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(a)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(b)), StringComparison.OrdinalIgnoreCase);

    private int MaxScroll => Math.Max(0, State.Rows.Count - MenuLayout.VisibleRows);

    private bool Selectable(int row) => row >= 0 && row < State.Rows.Count && State.Rows[row].State != MenuRowState.NoSpecs;

    private int? RowAt(Point2 at, SceneSize size)
    {
        var list = MenuLayout.List(size);
        if (!list.Contains(at))
        {
            return null;
        }

        var row = State.Scroll + ((at.Y - list.Top) / MenuLayout.RowHeight);
        return row < State.Rows.Count ? row : null;
    }

    private void Select(int row)
    {
        if (Selectable(row))
        {
            State = State with { Selected = row, Scroll = InView(row), OkEnabled = true };
        }
    }

    /// <summary>The scroll that keeps <paramref name="row"/> in view, changing the current scroll as little as possible.</summary>
    private int InView(int row)
    {
        if (row < 0)
        {
            return State.Scroll;
        }

        var scroll = Math.Min(State.Scroll, row);
        return Math.Clamp(Math.Max(scroll, row - MenuLayout.VisibleRows + 1), 0, MaxScroll);
    }

    private MenuAction Move(MenuKey key)
    {
        if (State.Selected < 0)
        {
            return MenuAction.None;
        }

        var last = State.Rows.Count - 1;
        var target = key switch
        {
            MenuKey.Up => Nearest(State.Selected - 1, -1),
            MenuKey.Down => Nearest(State.Selected + 1, 1),
            MenuKey.Home => Nearest(0, 1),
            MenuKey.End => Nearest(last, -1),
            MenuKey.PageUp => Nearest(Math.Max(0, State.Selected - MenuLayout.VisibleRows), -1) ?? Nearest(0, 1),
            MenuKey.PageDown => Nearest(Math.Min(last, State.Selected + MenuLayout.VisibleRows), 1) ?? Nearest(last, -1),
            _ => null,
        };
        if (target is int row)
        {
            Select(row);
        }

        return MenuAction.None;
    }

    /// <summary>The first row from <paramref name="start"/> in <paramref name="step"/>'s direction that can be chosen; null at the end (no wrapping).</summary>
    private int? Nearest(int start, int step)
    {
        for (var row = start; row >= 0 && row < State.Rows.Count; row += step)
        {
            if (Selectable(row))
            {
                return row;
            }
        }

        return null;
    }

    /// <summary>OK in the list: nothing without a selection; the current project closes with "already" (FR-022); setup asks first (D2).</summary>
    private MenuAction Ok()
    {
        if (!Selectable(State.Selected))
        {
            return MenuAction.None;
        }

        var row = State.Rows[State.Selected];
        if (row.IsCurrent)
        {
            return Close(MenuLogLines.Already(row.Name));
        }

        var path = paths[State.Selected];
        var setup = source.SetupLines(path);
        if (setup.Error is { } error)
        {
            State = State with { Mode = MenuMode.Confirm, SetupItems = [error], OkEnabled = false };
            return MenuAction.None;
        }

        if (row.State == MenuRowState.NeedsSetup || setup.Lines.Count > 0)
        {
            State = State with { Mode = MenuMode.Confirm, SetupItems = setup.Lines, OkEnabled = true };
            return MenuAction.None;
        }

        return SwitchTo(path, confirmed: false);
    }

    private MenuAction Confirmed() => State.OkEnabled ? SwitchTo(paths[State.Selected], confirmed: true) : MenuAction.None;

    private MenuAction BackToList()
    {
        State = State with { Mode = MenuMode.List, SetupItems = [], OkEnabled = Selectable(State.Selected) };
        return MenuAction.None;
    }

    private MenuAction SwitchTo(string path, bool confirmed)
    {
        State = MenuState.Closed(State.Root);
        return new MenuAction.Switch(path, confirmed);
    }

    private MenuAction.Close Close(string? line)
    {
        State = MenuState.Closed(State.Root);
        return new MenuAction.Close(line);
    }
}
