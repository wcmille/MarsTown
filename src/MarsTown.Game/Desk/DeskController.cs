using System.Globalization;
using System.Text.Json.Nodes;
using MarsTown.Colony.Permissions;
using MarsTown.Desk;
using MarsTown.Desk.Beacons;
using MarsTown.Scene;
using MarsTown.Store;

namespace MarsTown.Game.Desk;

/// <summary>
/// The desk panel in the window (T028). The window forwards the D key, Escape and left clicks; this class decides:
/// a beacon opens its list, an item is selected, an item's button starts a commander's action through
/// <see cref="DeskPanelSession"/> (unconfirmed first), and the dialog's Confirm or Cancel ends it. The desk JSON is read
/// fresh on opening, after each action and every <see cref="RefreshEvery"/>; nothing else is kept (FR-010).
/// </summary>
public sealed class DeskController
{
    public static readonly TimeSpan RefreshEvery = TimeSpan.FromSeconds(2);

    private static readonly string[] Targets = ["beacon", "item_box", "item_button_box", "dialog_button_box"];

    private readonly Func<JsonNode> read;
    private readonly DeskActions? actions;
    private readonly DeskPanelSession session = new();
    private DeskPanelState state = new();
    private JsonNode current = new JsonObject();
    private TimeSpan? lastRead;

    public DeskController(Func<JsonNode> read, DeskActions? actions)
    {
        ArgumentNullException.ThrowIfNull(read);
        this.read = read;
        this.actions = actions;
    }

    public bool IsOpen { get; private set; }

    /// <summary>What is open; <see cref="DeskPanelState.Confirmation"/> is the session's pending question.</summary>
    public DeskPanelState State => state with { Confirmation = session.Pending };

    public Scene.Scene Scene => DeskPanel.Build(current, State);

    /// <summary>The desk of a project folder, acting as the commander; null when the folder is not a project (FR-009).</summary>
    /// <summary>The desk's beacon kinds: 006's three, then Xavier's suggestions and Scrooge's findings (014 T034).</summary>
    internal static BeaconRegistry Beacons()
    {
        var registry = DeskBeacons.Default();
        registry.Register(new Workplaces.XavierSuggestionBeaconKind());
        registry.Register(new Workplaces.ScroogeFindingBeaconKind());
        return registry;
    }

    public static DeskController? ForFolder(string folder, IClock clock)
    {
        if (FolderCheck.Check(folder) is not null)
        {
            return null;
        }

        ColonyStore? store;
        try
        {
            store = new ColonyStore(RepositoryLocator.Locate(folder), clock);
        }
        catch (RepositoryNotFoundException)
        {
            store = null;
        }

        var actions = store is null ? null : new DeskActions(folder, store, DeskPermissions.Register(PermissionTable.Default), clock);
        return new DeskController(() => DeskView.Section(Beacons(), DeskContext.Open(folder, store)), actions);
    }

    public void Toggle()
    {
        if (IsOpen)
        {
            Close();
            return;
        }

        IsOpen = true;
        current = read();
    }

    public void Close()
    {
        IsOpen = false;
        session.Cancel();
        state = new DeskPanelState();
    }

    /// <summary>Reads the desk again when it is open and the last read is older than <see cref="RefreshEvery"/>.</summary>
    public void Update(TimeSpan now)
    {
        if (!IsOpen || (lastRead is TimeSpan last && now - last < RefreshEvery))
        {
            return;
        }

        lastRead = now;
        current = read();
    }

    /// <summary>A left click at a screen point; the panel is drawn without the map's camera.</summary>
    public void Click(Point2 point)
    {
        if (!IsOpen || Hit(point) is not { } hit)
        {
            return;
        }

        if (session.Pending is not null)
        {
            if (hit.ObjectId == "dialog:confirm")
            {
                session.Accept();
                state = state with { SelectedRef = null };
                current = read();
            }
            else if (hit.ObjectId == "dialog:cancel")
            {
                session.Cancel();
            }

            return;
        }

        switch (hit.Part)
        {
            case "beacon":
                state = new DeskPanelState(OpenKind: hit.ObjectId["beacon:".Length..]);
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
        var commander = DeskActor.Commander;
        Func<bool, DeskResult> action = verb switch
        {
            "mark-planned" => c => actions.MarkPlanned(commander, itemRef, c),
            "approve" => c => actions.ApproveMerge(commander, Id(itemRef), null, c),
            "reject" => c => actions.RejectMerge(commander, Id(itemRef), null, c),
            _ => c => actions.DeferMerge(commander, Id(itemRef), null, c),
        };
        if (session.Request(action).Status != DeskResult.NeedsConfirmation)
        {
            current = read();
        }
    }

    private static long Id(string itemRef) => long.Parse(itemRef, CultureInfo.InvariantCulture);

    /// <summary>The topmost clickable polygon under the point.</summary>
    private PolygonPrimitive? Hit(Point2 p) =>
        Scene.Primitives.Reverse().OfType<PolygonPrimitive>().FirstOrDefault(x => Targets.Contains(x.Part) && Contains(x.Points, p));

    /// <summary>Inside or on the edge of a convex polygon, in either winding.</summary>
    private static bool Contains(IReadOnlyList<Point2> polygon, Point2 p)
    {
        bool positive = false, negative = false;
        for (var i = 0; i < polygon.Count; i++)
        {
            var a = polygon[i];
            var b = polygon[(i + 1) % polygon.Count];
            var cross = ((long)(b.X - a.X) * (p.Y - a.Y)) - ((long)(b.Y - a.Y) * (p.X - a.X));
            positive |= cross > 0;
            negative |= cross < 0;
        }

        return !(positive && negative);
    }
}
