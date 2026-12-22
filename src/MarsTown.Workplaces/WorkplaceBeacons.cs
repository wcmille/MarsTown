using System.Globalization;
using MarsTown.Desk;
using MarsTown.Desk.Beacons;

namespace MarsTown.Workplaces;

/// <summary>006's beacon kind for Xavier's open suggestions, labeled "Xavier: N", over the review office (research R6, SC-004, A1 FR-015).</summary>
public sealed class XavierSuggestionBeaconKind : IBeaconKind
{
    public string Name => "xavier-suggestion";

    public string Label => "Xavier suggestions";

    public string Place => "review-office";

    public IReadOnlyList<BeaconItem> List(DeskContext context) =>
        WorkplaceBeacon.Items(context, WorkplaceAgents.Suggestions);

    public string LabelFor(IReadOnlyList<BeaconItem> items) => WorkplaceBeacon.Counted(WorkplaceAgents.Xavier, items);
}

/// <summary>
/// 006's beacon kind for all of Scrooge's open findings, over the audit office (A1 FR-016, D19): labeled
/// "Scrooge: &lt;title&gt;" for one, "Scrooge: N" for more; a finding that needs the developer's decision has the
/// note <see cref="NeedsDecision"/>.
/// </summary>
public sealed class ScroogeFindingBeaconKind : IBeaconKind
{
    public const string NeedsDecision = "needs a decision";

    public string Name => "scrooge-finding";

    public string Label => "Scrooge findings";

    public string Place => "audit-office";

    public IReadOnlyList<BeaconItem> List(DeskContext context) =>
        WorkplaceBeacon.Items(context, WorkplaceAgents.Findings, f => f.NeedsDecision ? NeedsDecision : null);

    public string LabelFor(IReadOnlyList<BeaconItem> items) =>
        items.Count == 1 ? $"{WorkplaceAgents.Scrooge}: {items[0].Subject}" : WorkplaceBeacon.Counted(WorkplaceAgents.Scrooge, items);
}

/// <summary>What the two kinds share: items from the store's open items, the subject cut for the list, the text whole.</summary>
internal static class WorkplaceBeacon
{
    public static IReadOnlyList<BeaconItem> Items(DeskContext context, Func<IReadOnlyList<OpenItem>, IReadOnlyList<OpenItem>> select, Func<OpenItem, string?>? note = null)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.Store is null)
        {
            return [];
        }

        return [.. select(OpenItems.Read(context.Store, context.Colony)).Select(i => new BeaconItem(i.Id, QuestionBeacon.Shorten(i.Title), i.Agent, i.RaisedAt, false, i.Title, note?.Invoke(i)))];
    }

    public static string Counted(string agent, IReadOnlyList<BeaconItem> items) =>
        $"{agent}: {items.Count.ToString(CultureInfo.InvariantCulture)}";
}
