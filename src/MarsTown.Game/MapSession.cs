using MarsTown.Presence;
using MarsTown.Scene;

namespace MarsTown.Game;

/// <summary>The colony JSON and history events JSON read at one moment, and feature 8's farm when there is one.</summary>
public sealed record ColonySnapshot(string Colony, string Events)
{
    public FarmLayer? Farm { get; init; }
}

/// <summary>
/// The window's state: the camera and the latest scene. The scene is rebuilt from the source every
/// <see cref="RefreshEvery"/> and when the window gains focus; the session keeps no colony state of its own (FR-001).
/// </summary>
public sealed class MapSession
{
    public static readonly TimeSpan RefreshEvery = TimeSpan.FromSeconds(2);

    private readonly Func<ColonySnapshot>? source;
    private readonly string? notAProject;
    private readonly Func<PresenceSnapshot>? presence;
    private readonly List<Scene.TickerLine> presenceLines = [];
    private PresenceSnapshot? previousPresence;
    private TimeSpan? lastBuilt;

    public MapSession(Func<ColonySnapshot> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        this.source = source;
    }

    /// <summary>A session that also reads presence snapshots (feature 005) for the ticker's arrival, departure and expiry lines.</summary>
    public MapSession(Func<ColonySnapshot> source, Func<PresenceSnapshot> presence)
        : this(source)
    {
        ArgumentNullException.ThrowIfNull(presence);
        this.presence = presence;
    }

    private MapSession(string notAProject) => this.notAProject = notAProject;

    public Camera Camera { get; private set; } = Camera.Default;

    public ColonyView View { get; private set; } = ColonyView.Empty;

    public Scene.Scene Scene { get; private set; } = SceneBuilder.Build(ColonyView.Empty, []);

    /// <summary>A session on a project folder, read through 003's model; a folder without specs/ shows only the plain message (FR-009).</summary>
    public static MapSession ForFolder(string folder) => ForFolder(folder, new Store.SystemClock());

    /// <summary>As <see cref="ForFolder(string)"/>, with the clock presence is measured by (feature 005).</summary>
    public static MapSession ForFolder(string folder, Store.IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        var message = FolderCheck.Check(folder);
        if (message is not null)
        {
            return new MapSession(message);
        }

        var source = new FolderSource(folder, clock);
        return source.HasPresence ? new MapSession(source.Colony, source.Presence) : new MapSession(source.Colony);
    }

    /// <summary>Rebuilds the scene when it is due or the window just gained focus; true when it did.</summary>
    public bool Update(TimeSpan now, bool focused)
    {
        if (lastBuilt is TimeSpan last && now - last < RefreshEvery && !focused)
        {
            return false;
        }

        lastBuilt = now;
        if (source is null)
        {
            View = ColonyView.Empty with { Refusal = notAProject };
            Scene = SceneBuilder.Build(View, []);
            return true;
        }

        var snapshot = source();
        View = ColonyReader.Read(snapshot.Colony);
        ReadPresence();
        Scene = SceneBuilder.Build(View, WithPresence(Ticker.Compose(View, Ticker.Read(snapshot.Events))), snapshot.Farm);
        return true;
    }

    /// <summary>
    /// Diffs the new presence snapshot with the previous one and keeps the lines (FR-014). The previous snapshot is
    /// kept here, in the UI, not in the presence library (research R8).
    /// </summary>
    private void ReadPresence()
    {
        if (presence is null)
        {
            return;
        }

        var next = presence();
        if (previousPresence is not null)
        {
            var at = Store.ColonyStore.FormatTime(next.At);
            presenceLines.AddRange(TickerLines.Diff(previousPresence, next).Select(l => new Scene.TickerLine(l.Source, at, l.Text, false)));
            if (presenceLines.Count > Ticker.MaxLines)
            {
                presenceLines.RemoveRange(0, presenceLines.Count - Ticker.MaxLines);
            }
        }

        previousPresence = next;
    }

    /// <summary>The ticker lines with the presence lines among them by time; lines without a time (warnings) stay first.</summary>
    private IReadOnlyList<Scene.TickerLine> WithPresence(IReadOnlyList<Scene.TickerLine> lines) =>
        presenceLines.Count == 0 ? lines : [.. lines.Concat(presenceLines).OrderBy(l => l.Time, StringComparer.Ordinal).TakeLast(Ticker.MaxLines)];

    public void Key(Direction direction) => Camera = Camera.Pan(direction);

    public void Wheel(int steps) => Camera = Camera.Zoom(steps);

    /// <summary>The full name under a screen point, for the tooltip.</summary>
    public string? HoverAt(Point2 screen) => Hover.At(Scene, View, Camera.ToWorld(screen));
}
