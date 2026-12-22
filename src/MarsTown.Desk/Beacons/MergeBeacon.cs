using System.Globalization;

namespace MarsTown.Desk.Beacons;

/// <summary>
/// Branches awaiting a merge decision: the pending <c>decision_request</c> rows Picard created
/// (<c>v_pending_decisions</c>); a deferred one stays and is marked. The branch name is text only (FR-012).
/// </summary>
public sealed class MergeBeacon : IBeaconKind
{
    public string Name => "merge";

    public string Label => "Branches awaiting a merge decision";

    /// <summary>Approve, Reject and Defer; the item's ref is the decision request's id.</summary>
    public IReadOnlyList<BeaconAction> Actions { get; } =
    [
        new("approve", "Approve", (desk, actor, itemRef, confirmed) => desk.ApproveMerge(actor, RequestId(itemRef), null, confirmed)),
        new("reject", "Reject", (desk, actor, itemRef, confirmed) => desk.RejectMerge(actor, RequestId(itemRef), null, confirmed)),
        new("defer", "Defer", (desk, actor, itemRef, confirmed) => desk.DeferMerge(actor, RequestId(itemRef), null, confirmed)),
    ];

    private static long RequestId(string itemRef) => long.Parse(itemRef, CultureInfo.InvariantCulture);

    public IReadOnlyList<BeaconItem> List(DeskContext context) =>
    [
        .. StoreRows.Of(context, store => store.PendingDecisions())
            .Where(r => (string?)r["detail"]?["subject_kind"] == "merge")
            .Select(r =>
            {
                var branch = (string?)r["detail"]?["subject"] ?? string.Empty;
                return new BeaconItem(
                    StoreRows.Ref(r),
                    branch,
                    (string)r["agent"]!,
                    (string)r["recorded_at"]!,
                    r["deferred"]!.GetValue<bool>(),
                    (string?)r["message"] ?? branch);
            }),
    ];
}
