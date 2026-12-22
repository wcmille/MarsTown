using System.Text.Json.Nodes;
using MarsTown.Carol.Git;
using MarsTown.Colony.Registry;
using MarsTown.Store;

namespace MarsTown.Carol;

/// <summary>An item as the colony shows it: the git facts, 003's short reason, and the classification (data-model.md).</summary>
public sealed record ShownItem(TrashEntry Entry, string Reason, string Class, string ClassReason, bool Overridden, bool WillNotSweep)
{
    public const string NotYetListed = "not_yet_listed";

    public JsonObject ToJson() => new()
    {
        ["kind"] = Entry.Kind,
        ["name"] = Entry.Name,
        ["reason"] = Reason,
        ["branch"] = Entry.Branch,
        ["class"] = Class,
        ["class_reason"] = ClassReason,
        ["overridden"] = Overridden,
        ["will_not_sweep"] = WillNotSweep,
    };
}

/// <summary>The trash part of the colony (contracts/trash-colony-json.md): the items, the pile and the list state.</summary>
public sealed record TrashView(IReadOnlyList<ShownItem> Items, int Count, string ListState)
{
    public CarolBeacon? Beacon { get; init; }

    public IReadOnlyList<string> Ticker { get; init; } = [];

    public int PileSize => PileSizer.Size(Count);

    /// <summary>The <c>trash</c> items and the <c>trash_pile</c>; the beacon goes to 006's desk (<see cref="CarolBeaconKind"/>).</summary>
    public JsonObject ToJson() => new()
    {
        ["trash"] = new JsonArray([.. Items.Select(i => (JsonNode)i.ToJson())]),
        ["trash_pile"] = PileJson(),
    };

    public JsonObject PileJson() => new()
    {
        ["count"] = Count,
        ["pile_size"] = PileSize,
        ["cap"] = PileSizer.Cap,
        ["list_state"] = ListState,
    };
}

/// <summary>The beacon for Carol's list at the colony center (data-model.md <c>Beacon</c>).</summary>
public sealed record CarolBeacon(string State, int RemoveCount, IReadOnlyList<string> WaitingFor, bool Approvable, IReadOnlyList<string> RestRuleOverrides)
{
    /// <summary>The list the beacon is for.</summary>
    public CarolList? List { get; init; }

    /// <summary>The items to remove: kind, name and the text shown for each.</summary>
    public IReadOnlyList<(string Kind, string Name, string Text)> Items { get; init; } = [];

    public const string Kind = "carol-list";
    public const string Label = "Carol's list";
    public const string ApprovedWaiting = "approved_waiting";
    public const string ApprovedReady = "approved_ready";

    /// <summary>This feature's fields after 006's beacon keys (contracts/trash-colony-json.md).</summary>
    public IReadOnlyList<KeyValuePair<string, JsonNode?>> Fields() =>
    [
        new("place", PlaceTypes.ColonyCenter),
        new("state", State),
        new("remove_count", RemoveCount),
        new("waiting_for", CarolEvents.NamesJson(WaitingFor)),
        new("approvable", Approvable),
        new("rest_rule_overrides", CarolEvents.NamesJson(RestRuleOverrides)),
    ];
}

/// <summary>Builds the trash section from git and the store; reads only (FR-001, FR-008).</summary>
public static class TrashSection
{
    /// <summary>How long Carol rests between runs; a list made sooner overrides the rule (research R8, FR-015).</summary>
    public static readonly TimeSpan RestPeriod = TimeSpan.FromHours(48);

    /// <summary>The ticker line of an approved list, also the approval's own message.</summary>
    internal const string ApprovedLine = "The developer approved Carol's list";

    /// <summary>The ticker line of a stale list, also the reason its approval is refused.</summary>
    internal const string StaleLine = "Carol's list is out of date: a fresh list is needed";

    public static TrashView Build(string repoPath, ColonyStore store, IClock clock)
    {
        var entries = TrashDeriver.Derive(GitFacts.Read(repoPath));
        var history = CarolEvents.History(store);
        var list = history.Lists.LastOrDefault();
        var working = WorkingAgents.Read(store);
        var items = entries.Select(e => Classify(e, list, ItemSafety.Of(e, working.In(e.Path)))).ToList();
        var state = ListState.Of(history, GitFacts.Fingerprint(entries), entries.Count);
        var gone = state == ListState.Sweeping ? GoneRemoveItems(list!, entries) : [];
        List<(string Kind, string Name, string Text)> removing =
            [.. items.Where(i => i.Class == ItemSafety.Remove).Select(i => (i.Entry.Kind, i.Entry.Name, i.ClassReason)), .. gone.Select(g => (g.Kind, g.Name, g.Reason))];
        var beacon = Beacon(state, removing.Count, RestRuleOverrides(history, items), working.Agents) is { } b ? b with { List = list, Items = removing } : null;
        return new TrashView(items, items.Count + gone.Count, state) { Beacon = beacon, Ticker = Ticker(history, beacon) };
    }

    /// <summary>The beacon, or null when there is no list waiting, it is swept, or it removes nothing (data-model.md).</summary>
    private static CarolBeacon? Beacon(string state, int removeCount, IReadOnlyList<string> overrides, IReadOnlyList<string> working)
    {
        var beaconState = state switch
        {
            ListState.AwaitingApproval or ListState.Stale or ListState.Sweeping => state,
            ListState.Approved => working.Count > 0 ? CarolBeacon.ApprovedWaiting : CarolBeacon.ApprovedReady,
            _ => null,
        };
        return beaconState is null || removeCount == 0
            ? null
            : new CarolBeacon(beaconState, removeCount, beaconState == CarolBeacon.ApprovedWaiting ? working : [], state == ListState.AwaitingApproval, overrides);
    }

    /// <summary>The remove items of a list made less than 48 hours after Carol's previous list; none otherwise.</summary>
    private static List<string> RestRuleOverrides(CarolHistory history, List<ShownItem> items)
    {
        if (history.Lists.Count < 2 || history.Lists[^1].MadeAt - history.Lists[^2].MadeAt >= RestPeriod)
        {
            return [];
        }

        return [.. items.Where(i => i.Class == ItemSafety.Remove).Select(i => i.Entry.Name)];
    }

    /// <summary>While Carol sweeps, the list's remove items already gone from git still count (research R6).</summary>
    private static List<ListedEntry> GoneRemoveItems(CarolList list, IReadOnlyList<TrashEntry> entries) =>
        [.. list.Items.Where(i => i.Class == ItemSafety.Remove && !entries.Any(e => e.Kind == i.Kind && e.Name == i.Name))];

    /// <summary>The ticker lines of data-model.md, in order; event text is data only.</summary>
    private static List<string> Ticker(CarolHistory history, CarolBeacon? beacon)
    {
        var lines = new List<string>();
        switch (beacon?.State)
        {
            case ListState.AwaitingApproval:
                lines.Add($"Carol's list is waiting for approval: {beacon.RemoveCount} to remove");
                break;
            case ListState.Stale:
                lines.Add(StaleLine);
                break;
            case CarolBeacon.ApprovedReady or CarolBeacon.ApprovedWaiting:
                lines.Add(ApprovedLine);
                if (beacon.State == CarolBeacon.ApprovedWaiting)
                {
                    lines.Add("Carol is waiting for " + string.Join(", ", beacon.WaitingFor));
                }

                break;
        }

        if (history.Lists.LastOrDefault() is { } list && history.Sweeps.LastOrDefault(s => s.ListId == list.Id && s.Done) is { } done)
        {
            lines.Add($"Carol swept {done.Removed.Count} items");
            lines.AddRange(done.Failed.Select(f => $"Carol could not remove {f.Name}: {f.Reason}"));
        }

        return lines;
    }

    /// <summary>The item with Carol's class lowered by the guard (research R5), or not yet listed.</summary>
    private static ShownItem Classify(TrashEntry entry, CarolList? list, Safety safety)
    {
        if (list?.Find(entry.Kind, entry.Name) is not { } listed)
        {
            return new ShownItem(entry, entry.Reason, ShownItem.NotYetListed, safety.Reason, false, !safety.SafeToRemove);
        }

        var (cls, reason, overridden) = ItemSafety.Shown(listed.Class, listed.Reason, safety);
        return new ShownItem(entry, entry.Reason, cls, reason, overridden, cls != ItemSafety.Remove);
    }
}
