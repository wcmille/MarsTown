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
/// switch of a game opened by argument, D1), and written only when the remembered project changes (FR-014). The write
/// also records the running CLI's path when there is one (D5), so a project set up from the menu can report.
/// </summary>
public sealed class MenuSettings(ISettingsStore store, SettingsRead? initial, string? cli = null)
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

        var next = Current with { Project = project, Cli = cli ?? Current.Cli };
        var written = store.Write(next);
        if (written.Ok)
        {
            current = next;
        }

        return written;
    }

    internal static bool SamePath(string? a, string? b) => a is not null && b is not null && SamePathOf(a, b);

    private static bool SamePathOf(string a, string b) =>
        string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(a)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(b)), StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// The settings store read at most once in a run (016 plan decision 5): later reads return the first answer, updated by
/// each successful write, so the resolver, the CLI record and the menu share one read.
/// </summary>
public sealed class ReadOnceSettings(ISettingsStore store) : ISettingsStore
{
    private readonly ISettingsStore store = store ?? throw new ArgumentNullException(nameof(store));
    private SettingsRead? read;

    public SettingsRead Read() => read ??= store.Read();

    public SettingsWrite Write(ProjectSettings settings)
    {
        var written = store.Write(settings);
        if (written.Ok)
        {
            read = new SettingsRead(SettingsState.Valid, settings);
        }

        return written;
    }

    /// <summary>
    /// Records the running CLI's path for the report shim (D5) when the file is valid and holds another one. A missing
    /// file is not created at launch (US3 sc.2) and an unreadable one is left as it is (D10); the first switch writes both.
    /// </summary>
    public void RecordCli(string? cli)
    {
        var current = Read();
        if (cli is not null && current.State == SettingsState.Valid && !MenuSettings.SamePath(current.Settings.Cli, cli))
        {
            Write(current.Settings with { Cli = cli });
        }
    }
}
