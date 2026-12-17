using MarsTown.Projects.Settings;

namespace MarsTown.Game.Menu;

/// <summary>What the window shows for one project folder: the map session and the desk's beacons (none outside a project).</summary>
public sealed record ProjectSession(MapSession Map, Desk.BeaconController? Beacons);

/// <summary>
/// The open project: its folder and its session. <see cref="Swap"/> replaces both in one step on the game thread
/// (016 research R8); the new session takes the window's size and the menu, so a frame never mixes two projects.
/// The old session holds no resource to dispose: the store opens a connection per call.
/// </summary>
public sealed class ProjectHost(string folder, ProjectSession session)
{
    public string Folder { get; private set; } = folder;

    public ProjectSession Session { get; private set; } = session ?? throw new ArgumentNullException(nameof(session));

    /// <summary>How many times a project was swapped in.</summary>
    public int Swaps { get; private set; }

    public void Swap(string folder, ProjectSession next)
    {
        ArgumentNullException.ThrowIfNull(next);
        next.Map.TakeWindowFrom(Session.Map);
        next.Map.Menu = Session.Map.Menu;
        (Folder, Session) = (folder, next);
        Swaps++;
    }
}

/// <summary>
/// The machine settings as the menu uses them: read at most once (at launch by the startup resolver, or at the first
/// switch of a game opened by argument, D1), and written only when the remembered project changes (FR-014).
/// </summary>
public sealed class MenuSettings(ISettingsStore store, SettingsRead? initial)
{
    private readonly ISettingsStore store = store ?? throw new ArgumentNullException(nameof(store));
    private ProjectSettings? current = initial?.Settings;

    public ProjectSettings Current => current ??= store.Read().Settings;

    /// <summary>Remembers <paramref name="project"/>; no write when it is already the remembered one.</summary>
    public SettingsWrite Remember(string project)
    {
        if (Current.Project is { } remembered && SamePath(remembered, project))
        {
            return new SettingsWrite(true, null);
        }

        var next = Current with { Project = project };
        var written = store.Write(next);
        if (written.Ok)
        {
            current = next;
        }

        return written;
    }

    internal static bool SamePath(string a, string b) =>
        string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(a)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(b)), StringComparison.OrdinalIgnoreCase);
}
