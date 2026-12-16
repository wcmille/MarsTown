using System.Globalization;
using MarsTown.Desk;
using MarsTown.Desk.Beacons;

namespace MarsTown.Workplaces;

/// <summary>006's beacon kind for Xavier's open suggestions, labeled "Xavier: N" (research R6, SC-004).</summary>
public sealed class XavierSuggestionBeaconKind : IBeaconKind
{
    public string Name => "xavier-suggestion";

    public string Label => "Xavier suggestions";

    public IReadOnlyList<BeaconItem> List(DeskContext context) =>
        WorkplaceBeacon.Items(context, WorkplaceAgents.Suggestions);

    public string LabelFor(IReadOnlyList<BeaconItem> items) => WorkplaceBeacon.Counted(WorkplaceAgents.Xavier, items);
}

/// <summary>
/// 006's beacon kind for Scrooge's open findings that need the developer's decision (research R6): labeled
/// "Scrooge: &lt;title&gt;" for one, "Scrooge: N" for more.
/// </summary>
public sealed class ScroogeFindingBeaconKind : IBeaconKind
{
    public string Name => "scrooge-finding";

    public string Label => "Scrooge findings";

    public IReadOnlyList<BeaconItem> List(DeskContext context) =>
        WorkplaceBeacon.Items(context, items => [.. WorkplaceAgents.Findings(items).Where(f => f.NeedsDecision)]);

    public string LabelFor(IReadOnlyList<BeaconItem> items) =>
        items.Count == 1 ? $"{WorkplaceAgents.Scrooge}: {items[0].Subject}" : WorkplaceBeacon.Counted(WorkplaceAgents.Scrooge, items);
}

/// <summary>What the two kinds share: items from the store's open items, the subject cut for the list, the text whole.</summary>
internal static class WorkplaceBeacon
{
    public static IReadOnlyList<BeaconItem> Items(DeskContext context, Func<IReadOnlyList<OpenItem>, IReadOnlyList<OpenItem>> select)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.Store is null)
        {
            return [];
        }

        return [.. select(OpenItems.Read(context.Store)).Select(i => new BeaconItem(i.Id, QuestionBeacon.Shorten(i.Title), i.Agent, i.RaisedAt, false, i.Title))];
    }

    public static string Counted(string agent, IReadOnlyList<BeaconItem> items) =>
        $"{agent}: {items.Count.ToString(CultureInfo.InvariantCulture)}";
}
