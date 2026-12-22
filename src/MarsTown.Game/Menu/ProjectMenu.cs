using MarsTown.Projects;
using MarsTown.Projects.Discovery;
using MarsTown.Projects.Provisioning;
using MarsTown.Projects.Settings;
using MarsTown.Scene;
using MarsTown.Scene.Menu;
using MarsTown.Store;
using Microsoft.Xna.Framework.Input;

namespace MarsTown.Game.Menu;

/// <summary>What the game reads and starts at launch; tests give fakes, <see cref="ForMachine"/> the real ones.</summary>
/// <param name="Settings">Makes the settings store; the render commands never call it (FR-012).</param>
/// <param name="CliPath">The path of the <c>marstown</c> CLI next to the game, for the report shim (D5); null when there is none.</param>
/// <param name="RunWindow">Runs the window on the opened project.</param>
public sealed record GameEnvironment(
    Func<ISettingsStore> Settings,
    IProjectFileSystem FileSystem,
    string CurrentDirectory,
    IClock Clock,
    string? CliPath,
    Action<ProjectMenu> RunWindow)
{
    /// <summary>Runs the colony reads and the project switches; at once unless set, in the background on this machine (performance).</summary>
    public IWorkRunner Work { get; init; } = InlineWork.Instance;

    /// <summary>This machine: %LOCALAPPDATA%\MarsTown, the disk, the current directory, the system clock and a real window.</summary>
    public static GameEnvironment ForMachine()
    {
        var cli = Path.Combine(AppContext.BaseDirectory, "marstown.dll");
        return new GameEnvironment(
            () => SettingsStore.ForMachine(PhysicalProjectFileSystem.Instance),
            PhysicalProjectFileSystem.Instance,
            Environment.CurrentDirectory,
            new SystemClock(),
            File.Exists(cli) ? cli : null,
            menu =>
            {
                using var window = new MapWindow(menu);
                window.Run();
            })
        {
            Work = BackgroundWork.Instance,
        };
    }
}

/// <summary>The lines of the setup confirmation (016 FR-021, D2, D18): one per item the plan would add, with its path.</summary>
public static class SetupList
{
    public static IReadOnlyList<string> Lines(ProvisioningPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var lines = plan.Items.Select(Line).OfType<string>().ToList();
        if (plan.Items.Any(i => i.Id is "P12" or "P13" && i.State == ItemState.Missing))
        {
            lines.Add(string.Empty);
            lines.Add("The hook script .marstown/tools/marstown-hook.ps1 and the hook");
            lines.Add("settings .claude/settings.local.json make this project's agents");
            lines.Add("report to MarsTown automatically when they start and stop.");
        }

        return lines;
    }

    private static string? Line(ProvisioningItem item) => (item.Mode, item.State) switch
    {
        (ItemMode.Folder, ItemState.Missing) => "create folder " + item.Target,
        (ItemMode.Create, ItemState.Missing) => "create " + item.Target,
        (ItemMode.Manifest, ItemState.Missing) => $"create {item.Target} (the list of what MarsTown added)",
        (ItemMode.EnsureStore, ItemState.Missing) => "create the colony database in the repository's git folder",
        (ItemMode.EnsureStore, ItemState.Outdated) => "update the colony database to the current schema",
        _ => null,
    };
}

/// <summary>The game's side of the menu (016 contracts/project-discovery.md rule 7): the root is listed afresh at each opening.</summary>
public sealed class GameMenuSource(MenuSettings settings, IProjectFileSystem fs, ProjectHost host, Func<string, ProvisioningPlan> plan) : IProjectMenuSource
{
    public MenuListing List()
    {
        var root = settings.Current.Root;
        return new MenuListing(ProjectDiscovery.Discover(root, fs), root, host.Folder);
    }

    public SetupLinesResult SetupLines(string path)
    {
        try
        {
            return SetupLinesResult.FromLines(SetupList.Lines(plan(path)));
        }
        catch (Exception e) when (e is ProjectNotUsableException or StoreException or IOException or UnauthorizedAccessException)
        {
            return SetupLinesResult.FromError("MarsTown cannot set this folder up: " + e.Message);
        }
    }
}

/// <summary>
/// The menu as the window uses it: the open project, the controller and the switcher. The window forwards input to
/// the controller and hands its answers to <see cref="Do"/>; <see cref="Show"/> gives the session the state to draw.
/// </summary>
public sealed class ProjectMenu(ProjectHost host, ProjectMenuController controller, ProjectSwitcher switcher)
{
    private static readonly TimeSpan DoubleClickTime = TimeSpan.FromMilliseconds(400);

    private (TimeSpan At, Point2 Where)? lastClick;

    public ProjectHost Host { get; } = host ?? throw new ArgumentNullException(nameof(host));

    public ProjectMenuController Controller { get; } = controller ?? throw new ArgumentNullException(nameof(controller));

    public ProjectSwitcher Switcher { get; } = switcher ?? throw new ArgumentNullException(nameof(switcher));

    /// <summary>The menu key of a window key, or null (D11: F2 opens).</summary>
    public static MenuKey? KeyFor(Keys key) => key switch
    {
        Keys.Up => MenuKey.Up,
        Keys.Down => MenuKey.Down,
        Keys.Home => MenuKey.Home,
        Keys.End => MenuKey.End,
        Keys.PageUp => MenuKey.PageUp,
        Keys.PageDown => MenuKey.PageDown,
        Keys.Enter => MenuKey.Enter,
        Keys.Escape => MenuKey.Escape,
        Keys.F2 => MenuKey.F2,
        _ => null,
    };

    /// <summary>The real switch steps for this machine: discovery's check, the slice-1 provisioner, 003's status sync and the window's parts.</summary>
    public static SwitchSteps Steps(MenuSettings settings, IProjectFileSystem fs, IClock clock)
    {
        var provisioner = new ProjectProvisioner(clock);
        var store = new ColonyStoreProvisioner(clock);
        return new SwitchSteps(
            path => ProjectDiscovery.Check(settings.Current.Root, path, fs),
            path => provisioner.Plan(path, fs, new GitRepositoryProbe(), store),
            plan => provisioner.Apply(plan, fs, store),
            path => Colony.GameStatusSync.Run(path, clock),
            path => Program.Parts(path, clock));
    }

    public void Do(MenuAction action)
    {
        if (Controller.IsOpen && Host.Session.Beacons is { IsOpen: true } beacons)
        {
            beacons.Close();
            Host.Session.Map.DeskOpen = false;
        }

        switch (action)
        {
            case MenuAction.Close { LogLine: { } line }:
                Host.Session.Map.AddNote(line);
                break;
            case MenuAction.Switch s:
                Switcher.Start(s.Path, s.Confirmed);
                break;
        }
    }

    /// <summary>
    /// One left click from the window's input queue (FR-034): on a rotate button it turns the map; on the menu button
    /// or the open dialog it goes to the menu (a second one within 400 ms at the same place is a double-click);
    /// otherwise to the beacons (006 FR-017).
    /// </summary>
    public void Click(Point2 at, TimeSpan now)
    {
        var map = Host.Session.Map;
        var size = map.Size;
        if (map.ClickRotate(at))
        {
            return;
        }

        if (!Controller.IsOpen && !MenuLayout.Button(size).Contains(at))
        {
            Host.Session.Beacons?.Click(map.Scene, map.Camera, at, size);
            return;
        }

        var isDouble = lastClick is { } last && now - last.At <= DoubleClickTime && Beacons.IsClick(last.Where, at);
        lastClick = isDouble ? null : (now, at);
        Do(isDouble ? Controller.DoubleClick(at, size) : Controller.Click(at, size));
    }

    /// <summary>Gives the open session the controller's state to draw (the session redraws only when it changed).</summary>
    public void Show() => Host.Session.Map.Menu = Controller.State;

    /// <summary>Once per frame: swaps in a project whose switch has finished, then shows the menu.</summary>
    public void Update()
    {
        Switcher.Collect();
        Show();
    }
}
