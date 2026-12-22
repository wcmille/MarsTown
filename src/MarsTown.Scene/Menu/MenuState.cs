namespace MarsTown.Scene.Menu;

/// <summary>What the project menu shows: nothing but the button, the list of projects, or the setup confirmation (016 contracts/menu-ui.md).</summary>
public enum MenuMode
{
    Closed,
    List,
    Confirm,
}

/// <summary>A row's setup state, as the scene draws it (016 FR-005): no mark, a setup icon and "needs setup", or grayed with "no specs yet".</summary>
public enum MenuRowState
{
    Ready,
    NeedsSetup,
    NoSpecs,
}

/// <summary>One project row: the folder name, its state, whether it is a linked worktree and whether it is the open project.</summary>
public sealed record MenuRow(string Name, MenuRowState State, bool IsWorktree, bool IsCurrent);

/// <summary>
/// The model the scene draws the menu from (FR-024): a pure value. <see cref="Selected"/> is a row index or -1;
/// <see cref="Scroll"/> is the first visible row; <see cref="Current"/> is the open folder, shown as "Current: path" when
/// no row is the current one; <see cref="Message"/> replaces the list when it is empty or the root cannot be read;
/// <see cref="SetupItems"/> are the lines of the Confirm mode.
/// </summary>
public sealed record MenuState(
    MenuMode Mode,
    IReadOnlyList<MenuRow> Rows,
    int Selected,
    int Scroll,
    string? Current,
    string Root,
    string? Message,
    IReadOnlyList<string> SetupItems,
    bool OkEnabled,
    bool ButtonHover)
{
    /// <summary>The closed menu: only the button is drawn.</summary>
    public static MenuState Closed(string root) => new(MenuMode.Closed, [], -1, 0, null, root, null, [], false, false);
}

/// <summary>What <see cref="SceneBuilder"/> adds on request (FR-025, D12): with no menu the scene is exactly as before.</summary>
public sealed record SceneOptions
{
    public static SceneOptions None { get; } = new();

    /// <summary>The project menu to draw: the button, the log shifted by the button's width, and the dialog when open.</summary>
    public MenuState? ProjectMenu { get; init; }

    /// <summary>Which of the 8 views the map is drawn in (FR-031): steps of 45 degrees, 0 the default, taken modulo 8.</summary>
    public int View { get; init; }

    /// <summary>Draw the two rotate buttons (FR-032); only the window asks, so rendered pictures have none.</summary>
    public bool RotateButtons { get; init; }

    /// <summary>The sound control to draw at the right end of the ticker strip (015 D5); only the window sets it, so rendered pictures have none.</summary>
    public SoundControlState? Sound { get; init; }

    /// <summary>
    /// The time walking figures are drawn at (005 FR-024); null draws them at the colony's presence time, the time of the
    /// last read.
    /// </summary>
    public DateTimeOffset? At { get; init; }
}
