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

    private static readonly string[] Targets = ["strip_beacon", "close_box", "item_box", "item_button_box", "dialog_button_box"];

    /// <summary>The game's beacon kinds, whose declared actions the panel's buttons name and run.</summary>
    private static readonly IReadOnlyList<IBeaconKind> Kinds = Registry().Kinds;

    private readonly Func<JsonNode> read;
    private readonly DeskActions? actions;
    private readonly DeskPanelSession session = new();
    private BeaconPanelState state = new();
    private JsonNode current = new JsonObject();
    private TimeSpan? lastRead;
    private bool justOpened;
    private (JsonNode Desk, BeaconPanelState State, SceneSize Size, Scene.Scene Scene)? panel;
    private Func<string>? mapColony;
    private string? seenColony;

    public BeaconController(Func<JsonNode> read, DeskActions? actions)
    {
        ArgumentNullException.ThrowIfNull(read);
        this.read = read;
        this.actions = actions;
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

    /// <summary>The actions a kind declares for its selected items, in button order; none for an unknown kind.</summary>
    public static IReadOnlyList<BeaconAction> ActionsOf(string kind) => Kinds.FirstOrDefault(k => k.Name == kind)?.Actions ?? [];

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
        return new BeaconController(() => DeskView.Section(Registry(), DeskContext.Open(folder, store)), actions);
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
            panel = built = (current, state, size, BeaconPanel.Build(current, state, size));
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
                var kinds = Beacons.Kinds(map);
                if (kinds.Count > 0)
                {
                    var at = Focus is null ? -1 : kinds.ToList().IndexOf(Focus);
                    var step = key == BeaconKey.Next ? 1 : -1;
                    var next = at < 0 ? (step > 0 ? 0 : kinds.Count - 1) : (((at + step) % kinds.Count) + kinds.Count) % kinds.Count;
                    Focus = kinds[next];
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

    private void ClickPanel(Point2 screen, SceneSize size)
    {
        var hit = Panel(size).Primitives.Reverse().OfType<PolygonPrimitive>().FirstOrDefault(p => Targets.Contains(p.Part) && Hover.Contains(p.Points, screen));
        if (session.Pending is not null)
        {
            if (hit?.ObjectId == "dialog:confirm")
            {
                session.Accept();
                state = state with { SelectedRef = null };
                ReadFolder();
            }
            else if (hit?.ObjectId == "dialog:cancel")
            {
                session.Cancel();
            }

            return;
        }

        if (hit is null)
        {
            if (!BeaconPanel.Box(size).Contains(screen))
            {
                Close();
            }

            return;
        }

        switch (hit.Part)
        {
            case "close_box":
                Close();
                break;
            case "strip_beacon":
                state = new BeaconPanelState(OpenKind: hit.ObjectId["strip:".Length..]);
                break;
            case "item_box":
                var itemRef = hit.ObjectId["item:".Length..];
                state = state with { SelectedRef = state.SelectedRef == itemRef ? null : itemRef };
                break;
            case "item_button_box":
                Run(hit.ObjectId);
                break;
        }
    }

    /// <summary>Runs <c>action:{verb}:{ref}</c> as the commander; an action that needs no confirmation refreshes at once.</summary>
    private void Run(string objectId)
    {
        if (actions is null)
        {
            return;
        }

        var parts = objectId.Split(':', 3);
        var (verb, itemRef) = (parts[1], parts[2]);
        if (Kinds.SelectMany(k => k.Actions).FirstOrDefault(a => a.Verb == verb) is not { } action)
        {
            return;
        }

        if (session.Request(c => action.Run(actions, DeskActor.Commander, itemRef, c)).Status != DeskResult.NeedsConfirmation)
        {
            ReadFolder();
        }
    }
}
