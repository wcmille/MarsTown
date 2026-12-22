using MarsTown.Colony.Registry;
using MarsTown.Scene;

namespace MarsTown.Game;

/// <summary>The marstown-game command (contracts/game-command.md).</summary>
public static class Program
{
    private const string Usage = "marstown-game: usage: marstown-game --render <colony.json> [--events <events.json>] [--sprites <folder>] [--hover <object-id>] [--size WxH] [--rotate 0-7] <out.png> | --render-sheet <out.png> | [<folder>]";

    /// <summary>The smallest and largest side of a headless render, in pixels (contracts/game-command.md).</summary>
    public const int MinRenderSide = 320;

    public const int MaxRenderSide = 8192;

    private static readonly string[] RenderOptions = ["--events", "--sprites", "--hover", "--size", "--rotate"];

    public static int Main(string[] args) => Run(args, Console.Error);

    public static int Run(string[] args, TextWriter error) => Run(args, error, Menu.GameEnvironment.ForMachine());

    /// <summary>
    /// The command with the given environment. The folder is optional (016 FR-011, D1): with one it opens as in 004
    /// and the settings are not read; without one the startup resolver picks the remembered project or the current
    /// directory. The render commands never touch the settings (FR-012).
    /// </summary>
    public static int Run(string[] args, TextWriter error, Menu.GameEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(error);
        ArgumentNullException.ThrowIfNull(environment);
        return args switch
        {
            ["--render", var colony, .. var rest] when rest.Length % 2 == 1 => Render(colony, rest, error),
            ["--render-sheet", var output] => RenderSheet(output, error),
            [] => Open(null, environment),
            [var folder] when !folder.StartsWith("--", StringComparison.Ordinal) => Open(folder, environment),
            _ => Fail(error, Usage),
        };
    }

    /// <summary>The render command: option pairs, then the output file; an unknown or repeated option is exit code 2.</summary>
    private static int Render(string colonyFile, string[] rest, TextWriter error)
    {
        var options = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = 0; i < rest.Length - 1; i += 2)
        {
            if (!RenderOptions.Contains(rest[i]) || !options.TryAdd(rest[i], rest[i + 1]))
            {
                return Fail(error, Usage);
            }
        }

        SceneSize? size = null;
        if (options.TryGetValue("--size", out var sizeText))
        {
            size = ParseSize(sizeText);
            if (size is null)
            {
                return Fail(error, $"marstown-game: bad --size {sizeText}: give WxH, each side {MinRenderSide} to {MaxRenderSide}");
            }
        }

        var view = 0;
        if (options.TryGetValue("--rotate", out var turn))
        {
            if (turn.Length != 1 || turn[0] is < '0' or > '7')
            {
                return Fail(error, $"marstown-game: bad --rotate {turn}: give a view from 0 to 7");
            }

            view = turn[0] - '0';
        }

        return Render(colonyFile, options.GetValueOrDefault("--events"), options.GetValueOrDefault("--sprites"), options.GetValueOrDefault("--hover"), size ?? SceneSize.Default, view, rest[^1], error);
    }

    /// <summary>"WxH" with each side from <see cref="MinRenderSide"/> to <see cref="MaxRenderSide"/>; null otherwise.</summary>
    private static SceneSize? ParseSize(string text)
    {
        var parts = text.Split('x');
        return parts.Length == 2
            && int.TryParse(parts[0], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var w)
            && int.TryParse(parts[1], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var h)
            && w is >= MinRenderSide and <= MaxRenderSide && h is >= MinRenderSide and <= MaxRenderSide
            ? new SceneSize(w, h)
            : null;
    }

    private static int Render(string colonyFile, string? eventsFile, string? spriteFolder, string? hover, SceneSize size, int heading, string output, TextWriter error)
    {
        if (!TryRead(colonyFile, error, out var colony))
        {
            return 2;
        }

        var events = "";
        if (eventsFile is not null && !TryRead(eventsFile, error, out events))
        {
            return 2;
        }

        if (spriteFolder is not null && !Directory.Exists(spriteFolder))
        {
            error.WriteLine($"marstown-game: cannot read sprite folder {spriteFolder}");
            return 2;
        }

        var view = ColonyReader.Read(colony);
        Scene.Sprites.ISpriteSet sprites = spriteFolder is null ? Scene.Sprites.EmptySpriteSet.Instance : new Scene.Sprites.FolderSpriteSet(spriteFolder);
        var scene = SceneBuilder.Build(view, Ticker.Compose(view, Ticker.Read(events)), null, sprites, size, new Scene.Menu.SceneOptions { View = heading }).WithHover(hover);
        var camera = Camera.Default.Resize(new Bounds(0, 0, SceneBuilder.Width, SceneBuilder.Height - SceneBuilder.TickerStripHeight), scene.MapArea);
        return TryWrite(output, SceneImage.Png(scene, camera), error) ? 0 : 2;
    }

    /// <summary>The sample sheet of every map-object kind in 003's registry (FR-012).</summary>
    private static int RenderSheet(string output, TextWriter error)
    {
        return TryWrite(output, SceneImage.Png(SampleSheet.Build(ObjectKinds.All)), error) ? 0 : 2;
    }

    /// <summary>
    /// Opens the window on the folder the startup decision gives, with the project menu (016); a folder without specs/
    /// shows the plain message (FR-009). The decision's note goes into the ticker from Watney.
    /// </summary>
    private static int Open(string? folder, Menu.GameEnvironment environment)
    {
        var store = new Menu.ReadOnceSettings(environment.Settings());
        var decision = Projects.Settings.StartupResolver.Resolve(folder, environment.CurrentDirectory, store, environment.FileSystem);
        if (folder is null)
        {
            store.RecordCli(environment.CliPath);
        }

        var settings = new Menu.MenuSettings(store, null, environment.CliPath);
        var (session, beacons) = Launch(decision.Folder, environment.Clock);
        session.Work = environment.Work;
        if (decision.Note is { } note)
        {
            session.AddNote(note);
        }

        var host = new Menu.ProjectHost(decision.Folder, new Menu.ProjectSession(session, beacons));
        var steps = Menu.ProjectMenu.Steps(settings, environment.FileSystem, environment.Clock);
        var controller = new Menu.ProjectMenuController(new Menu.GameMenuSource(settings, environment.FileSystem, host, steps.Plan));
        var menu = new Menu.ProjectMenu(host, controller, new Menu.ProjectSwitcher(host, settings, steps, environment.Work));
        menu.Show();
        environment.RunWindow(menu);
        return 0;
    }

    /// <summary>
    /// The window's parts for a folder. First runs 003's status sync once, before the first draw: the game's one write,
    /// through the store port (004 FR-015, 003 FR-014). It does nothing, and shows no error, without a repository, a
    /// store or a readable store; the render commands never call this.
    /// </summary>
    public static (MapSession Session, Desk.BeaconController? Beacons) Launch(string folder, Store.IClock clock) =>
        Launch(folder, clock, Store.RepositoryLocator.TryLocate);

    /// <summary>As above, finding the folder's repository through <paramref name="locate"/>.</summary>
    public static (MapSession Session, Desk.BeaconController? Beacons) Launch(string folder, Store.IClock clock, Func<string, Store.RepositoryInfo?> locate)
    {
        ArgumentNullException.ThrowIfNull(locate);
        var repository = FolderCheck.Check(folder, Colony.Sources.SpecLayout.HasSpecs) is null ? locate(folder) : null;
        Colony.GameStatusSync.Run(folder, repository, clock);
        var parts = Parts(folder, clock, repository);
        return (parts.Map, parts.Beacons);
    }

    /// <summary>The map of a folder and its beacons, whose open panel refreshes from the map's reads (006 US6).</summary>
    public static Menu.ProjectSession Parts(string folder, Store.IClock clock) =>
        Parts(folder, clock, FolderCheck.Check(folder, Colony.Sources.SpecLayout.HasSpecs) is null ? Store.RepositoryLocator.TryLocate(folder) : null);

    /// <summary>As above with the folder's repository already located (null: none). The folder is composed once: the map and the beacons share its store and beacon registry.</summary>
    public static Menu.ProjectSession Parts(string folder, Store.IClock clock, Store.RepositoryInfo? repository)
    {
        var composed = Composition.ComposedFolder.Open(folder, clock, repository);
        var map = MapSession.ForFolder(composed);
        var beacons = Desk.BeaconController.ForFolder(composed);
        beacons?.Follow(map);
        return new Menu.ProjectSession(map, beacons);
    }

    private static bool TryWrite(string output, byte[] bytes, TextWriter error)
    {
        try
        {
            File.WriteAllBytes(output, bytes);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            error.WriteLine($"marstown-game: cannot write {output}: {e.Message}");
            return false;
        }
    }

    private static bool TryRead(string path, TextWriter error, out string text)
    {
        try
        {
            text = File.ReadAllText(path);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            error.WriteLine($"marstown-game: cannot read {path}: {e.Message}");
            text = "";
            return false;
        }
    }

    private static int Fail(TextWriter error, string message)
    {
        error.WriteLine(message);
        return 2;
    }
}
