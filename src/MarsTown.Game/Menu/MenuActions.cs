using MarsTown.Projects.Discovery;

namespace MarsTown.Game.Menu;

/// <summary>The keys the project menu takes (016 FR-007, D11).</summary>
public enum MenuKey
{
    Up,
    Down,
    Home,
    End,
    PageUp,
    PageDown,
    Enter,
    Escape,
    F2,
}

/// <summary>What the window does after a menu event: nothing, close with an optional log line, or switch to a project.</summary>
public abstract record MenuAction
{
    public static MenuAction None { get; } = new NoAction();

    public sealed record NoAction : MenuAction;

    public sealed record Close(string? LogLine) : MenuAction;

    /// <summary>Switch to <paramref name="Path"/>; <paramref name="Confirmed"/> when the developer accepted the setup list (D2).</summary>
    public sealed record Switch(string Path, bool Confirmed) : MenuAction;
}

/// <summary>What the dialog lists when it opens: discovery's result, the root and the open folder.</summary>
public sealed record MenuListing(DiscoveryResult Discovery, string Root, string? Current);

/// <summary>Result of checking what setup a project needs: either the plan lines, or an error message if it cannot be planned.</summary>
public sealed record SetupLinesResult(IReadOnlyList<string> Lines, string? Error = null)
{
    public static SetupLinesResult FromLines(IReadOnlyList<string> lines) => new(lines);

    public static SetupLinesResult FromError(string message) => new([], message);
}

/// <summary>Where the controller gets the list and the setup lines (the game reads the disk; tests give fakes).</summary>
public interface IProjectMenuSource
{
    MenuListing List();

    /// <summary>The lines of the setup confirmation for a project, or an error if planning fails (FR-021).</summary>
    SetupLinesResult SetupLines(string path);
}
