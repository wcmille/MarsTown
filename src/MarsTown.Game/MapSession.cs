using MarsTown.Colony;
using MarsTown.Scene;

namespace MarsTown.Game;

/// <summary>The colony JSON and history events JSON read at one moment.</summary>
public sealed record ColonySnapshot(string Colony, string Events);

/// <summary>
/// The window's state: the camera and the latest scene. The scene is rebuilt from the source every
/// <see cref="RefreshEvery"/> and when the window gains focus; the session keeps no colony state of its own (FR-001).
/// </summary>
public sealed class MapSession
{
    public static readonly TimeSpan RefreshEvery = TimeSpan.FromSeconds(2);

    private readonly Func<ColonySnapshot>? source;
    private readonly string? notAProject;
    private TimeSpan? lastBuilt;

    public MapSession(Func<ColonySnapshot> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        this.source = source;
    }

    private MapSession(string notAProject) => this.notAProject = notAProject;

    public Camera Camera { get; private set; } = Camera.Default;

    public ColonyView View { get; private set; } = ColonyView.Empty;

    public Scene.Scene Scene { get; private set; } = SceneBuilder.Build(ColonyView.Empty, []);

    /// <summary>A session on a project folder, read through 003's model; a folder without specs/ shows only the plain message (FR-009).</summary>
    public static MapSession ForFolder(string folder)
    {
        var message = FolderCheck.Check(folder);
        return message is null ? new MapSession(() => ReadFolder(folder)) : new MapSession(message);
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
        Scene = SceneBuilder.Build(View, Ticker.Compose(View, Ticker.Read(snapshot.Events)));
        return true;
    }

    public void Key(Direction direction) => Camera = Camera.Pan(direction);

    public void Wheel(int steps) => Camera = Camera.Zoom(steps);

    /// <summary>The full name under a screen point, for the tooltip.</summary>
    public string? HoverAt(Point2 screen) => Hover.At(Scene, View, Camera.ToWorld(screen));

    private static ColonySnapshot ReadFolder(string folder)
    {
        try
        {
            return new ColonySnapshot(ColonyJson.Write(ColonyOpener.Open(folder, store: null)), "");
        }
        catch (NoSpecsException)
        {
            return new ColonySnapshot("", "");
        }
    }
}
