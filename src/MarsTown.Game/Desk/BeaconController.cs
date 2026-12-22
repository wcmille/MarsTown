using System.Text.Json.Nodes;
using MarsTown.Colony.Permissions;
using MarsTown.Colony.Sources;
using MarsTown.Desk;
using MarsTown.Desk.Beacons;
using MarsTown.Scene;
using MarsTown.Store;
using Microsoft.Xna.Framework.Input;

namespace MarsTown.Game.Desk;

/// <summary>The keys of the beacons (006 FR-020, D2): B, Shift+B, Enter and Escape. There is no D key.</summary>
public enum BeaconKey
{
    Next,
    Previous,
    Enter,
    Escape,
}

/// <summary>
/// The beacons and the list panel in the window (006 US6, T043). The window forwards left clicks (already filtered by
/// <see cref="Beacons.IsClick"/>) and keys with the map scene and camera it draws; this class decides: a beacon opens
/// the panel at its kind, the colony center at the first kind that has items (D5); in the panel a strip icon switches
/// the kind, an item is selected, an item's button starts a commander's action through <see cref="DeskPanelSession"/>
/// (unconfirmed first), Confirm or Cancel ends it, the close mark or a click outside closes it. It keeps view state
/// only (open kind, selected item, focus); the desk JSON is read fresh on opening, after each action and every
/// <see cref="RefreshEvery"/> while open (FR-010).
/// </summary>
public sealed class BeaconController
{
    public static readonly TimeSpan RefreshEvery = TimeSpan.FromSeconds(2);

    private readonly Func<JsonNode> read;
    private readonly DeskActions? actions;
    private readonly BeaconKinds kinds;
    private readonly DeskPanelSession session = new();
    private BeaconPanelState state = new();
    private JsonNode current = new JsonObject();
    private TimeSpan? lastRead;
    private bool justOpened;
    private (JsonNode Desk, BeaconPanelState State, SceneSize Size, Scene.Scene Scene)? panel;
    private Func<string>? mapColony;
    private string? seenColony;

    /// <summary>The controller over the game's beacon kinds (<see cref="Registry"/>).</summary>
    public BeaconController(Func<JsonNode> read, DeskActions? actions)
        : this(read, actions, new BeaconKinds(Registry()))
    {
    }

    /// <summary>The controller over <paramref name="kinds"/>, whose declared actions the panel's buttons name and run.</summary>
    public BeaconController(Func<JsonNode> read, DeskActions? actions, BeaconKinds kinds)
    {
        ArgumentNullException.ThrowIfNull(read);
        ArgumentNullException.ThrowIfNull(kinds);
        this.read = read;
        this.actions = actions;
        this.kinds = kinds;
    }

    public bool IsOpen { get; private set; }

    /// <summary>The kind of the focused beacon (B, Shift+B); null for none.</summary>
    public string? Focus { get; private set; }

    /// <summary>What is open; <see cref="BeaconPanelState.Confirmation"/> is the session's pending question.</summary>
    public BeaconPanelState State => state with { Confirmation = session.Pending };

    /// <summary>The game's beacon kinds: 006's three, then Xavier's suggestions and Scrooge's findings (014).</summary>
    public static BeaconRegistry Registry()
    {
        var registry = DeskBeacons.Default();
        registry.Register(new Workplaces.XavierSuggestionBeaconKind());
        registry.Register(new Workplaces.ScroogeFindingBeaconKind());
        return registry;
    }

    /// <summary>The beacons of a project folder, acting as the commander; null when the folder is not a project (FR-009).</summary>
    public static BeaconController? ForFolder(string folder, IClock clock) =>
        ForFolder(folder, clock, FolderCheck.Check(folder, SpecLayout.HasSpecs) is null ? RepositoryLocator.TryLocate(folder) : null);

    /// <summary>As above with the folder's repository already located (null: none), so the caller locates it once.</summary>
    public static BeaconController? ForFolder(string folder, IClock clock, RepositoryInfo? repository)
    {
        if (FolderCheck.Check(folder, SpecLayout.HasSpecs) is not null)
        {
            return null;
        }

        var store = repository is null ? null : new ColonyStore(repository, clock);
        var actions = store is null ? null : new DeskActions(folder, store, DeskPermissions.Register(PermissionTable.Default), clock);
        var registry = Registry();
        return new BeaconController(() => DeskView.Section(registry, DeskContext.Open(folder, store)), actions, new BeaconKinds(registry));
    }

    /// <summary>Takes the periodic refresh from the desk section of <paramref name="map"/>'s colony reads.</summary>
    public void Follow(MapSession map)
    {
        ArgumentNullException.ThrowIfNull(map);
        mapColony = () => map.LastColony;
    }

    /// <summary>The beacon key of a pressed key, or null; there is no D key (D2).</summary>
    public static BeaconKey? KeyFor(Keys key, bool shift) => key switch
    {
        Keys.B => shift ? BeaconKey.Previous : BeaconKey.Next,
        Keys.Enter => BeaconKey.Enter,
        Keys.Escape => BeaconKey.Escape,
        _ => null,
    };

    /// <summary>The list panel at the window's size, drawn over the map with no camera; built again only when the desk, the state or the size changes.</summary>
    public Scene.Scene Panel(SceneSize size)
    {
        var state = State;
        if (panel is not { } built || !ReferenceEquals(built.Desk, current) || built.State != state || built.Size != size)
        {
            panel = built = (current, state, size, BeaconPanel.Build(current, state, size, kinds));
        }

        return built.Scene;
    }

    /// <summary>The map with the focused beacon's ring; the map alone while the panel is open.</summary>
    public Scene.Scene Map(Scene.Scene map) => IsOpen ? map : Beacons.WithFocus(map, Focus);

    /// <summary>A left click at a window point: to the panel when it is open, else to the map's beacons and colony center.</summary>
    public void Click(Scene.Scene map, Camera camera, Point2 screen, SceneSize size)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(camera);
        if (IsOpen)
        {
            ClickPanel(screen, size);
            return;
        }

        var world = camera.ToWorld(screen);
        if (Beacons.At(map, world) is string kind)
        {
            Open(kind);
        }
        else if (OnColonyCenter(map, world))
        {
            Open(null);
        }
    }

    /// <summary>B and Shift+B move the focus through the map's beacons, Enter opens the focused one, Escape closes the panel.</summary>
    public void Key(BeaconKey key, Scene.Scene map)
    {
        ArgumentNullException.ThrowIfNull(map);
        switch (key)
        {
            case BeaconKey.Escape:
                Close();
                break;
            case BeaconKey.Enter when !IsOpen && Focus is not null:
                Open(Focus);
                break;
            case BeaconKey.Next or BeaconKey.Previous when !IsOpen:
                var shown = Beacons.Kinds(map);
                if (shown.Count > 0)
                {
                    var at = Focus is null ? -1 : shown.ToList().IndexOf(Focus);
                    var step = key == BeaconKey.Next ? 1 : -1;
                    var next = at < 0 ? (step > 0 ? 0 : shown.Count - 1) : (((at + step) % shown.Count) + shown.Count) % shown.Count;
                    Focus = shown[next];
                }

                break;
        }
    }

    public void Close()
    {
        IsOpen = false;
        session.Cancel();
        state = new BeaconPanelState();
    }

    /// <summary>Reads the desk again when the panel is open and the last read is older than <see cref="RefreshEvery"/>.</summary>
    public void Update(TimeSpan now)
    {
        if (!IsOpen)
        {
            return;
        }

        if (justOpened)
        {
            justOpened = false;
            lastRead = now;
            return;
        }

        if (lastRead is TimeSpan last && now - last < RefreshEvery)
        {
            return;
        }

        lastRead = now;
        Refresh();
    }

    /// <summary>The folder read: the whole colony derived again. The map read seen at this moment is older, so it is skipped.</summary>
    private void ReadFolder()
    {
        current = read();
        seenColony = mapColony?.Invoke();
    }

    /// <summary>The periodic refresh: the desk section of the map's newest read when following a map, none when the map has read nothing new.</summary>
    private void Refresh()
    {
        if (mapColony is null)
        {
            ReadFolder();
            return;
        }

        var colony = mapColony();
        if (string.Equals(colony, seenColony, StringComparison.Ordinal))
        {
            return;
        }

        seenColony = colony;
        current = colony.Length > 0 && JsonNode.Parse(colony)?["desk"] is { } desk ? desk.DeepClone() : new JsonObject();
    }

    private void Open(string? kind)
    {
        IsOpen = true;
        justOpened = true;
        state = new BeaconPanelState(OpenKind: kind);
        ReadFolder();
    }

    private static bool OnColonyCenter(Scene.Scene map, Point2 world) =>
        map.Primitives.OfType<PolygonPrimitive>().Any(p => p.Kind == "colony-center" && Hover.Contains(p.Points, world));

    /// <summary>The topmost target under <paramref name="screen"/> on the panel; null for none.</summary>
    private PanelTarget? TargetAt(Point2 screen, SceneSize size) =>
        Panel(size).Primitives.Reverse().OfType<PolygonPrimitive>().Where(p => Hover.Contains(p.Points, screen)).Select(PanelTarget.Of).OfType<PanelTarget>().FirstOrDefault();

    /// <summary>While a confirmation is pending only Confirm and Cancel act; else a target acts, and a click outside the panel closes it.</summary>
    private void ClickPanel(Point2 screen, SceneSize size)
    {
        var hit = TargetAt(screen, size);
        if (session.Pending is not null)
        {
            Answer(hit);
            return;
        }

        switch (hit)
        {
            case null when !BeaconPanel.Box(size).Contains(screen):
            case PanelTarget.Close:
                Close();
                break;
            case PanelTarget.Strip strip:
                state = new BeaconPanelState(OpenKind: strip.Kind);
                break;
            case PanelTarget.Item item:
                state = state with { SelectedRef = state.SelectedRef == item.Ref ? null : item.Ref };
                break;
            case PanelTarget.Button button:
                Run(button);
                break;
        }
    }

    private void Answer(PanelTarget? hit)
    {
        switch (hit)
        {
            case PanelTarget.Confirm:
                session.Accept();
                state = state with { SelectedRef = null };
                ReadFolder();
                break;
            case PanelTarget.Cancel:
                session.Cancel();
                break;
        }
    }

    /// <summary>
    /// Runs the pressed button as the commander: the action the open list's kind declares for its verb. An action that
    /// needs no confirmation refreshes at once.
    /// </summary>
    private void Run(PanelTarget.Button button)
    {
        if (actions is null || kinds.Action(BeaconPanel.OpenKind(current, state), button.Verb) is not { } action)
        {
            return;
        }

        var itemRef = button.Ref ?? string.Empty;
        if (session.Request(c => action.Run(actions, DeskActor.Commander, itemRef, c)).Status != DeskResult.NeedsConfirmation)
        {
            ReadFolder();
        }
    }
}
