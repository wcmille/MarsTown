using System.Text.Json.Nodes;
using MarsTown.Colony.Permissions;
using MarsTown.Store;

namespace MarsTown.Carol;

public enum ApprovalOutcome
{
    Recorded,
    NeedsConfirmation,
    Refused,
    Stale,
    NotAwaiting,
}

/// <summary>The outcome of an approval, the item names to confirm (48-hour rule), and the text for the ticker.</summary>
public sealed record ApprovalResult(ApprovalOutcome Outcome, IReadOnlyList<string> Names, string Message);

/// <summary>
/// The developer's approval of Carol's list (research R9). It writes one <c>carol_approval</c> event and nothing else:
/// the game never deletes, commits, merges or pushes (FR-007, FR-008). Carol acts on the event.
/// </summary>
public static class ApprovalService
{
    public static ApprovalResult Approve(string repoPath, ColonyStore store, string actor, long listId, bool confirmedRestOverride) =>
        Approve(CarolPermissions.Default(), repoPath, store, actor, listId, confirmedRestOverride);

    /// <summary>
    /// Approves with <paramref name="table"/>'s <c>approve-carol-list</c> row. A refusal writes nothing here; 003's
    /// action path records refusals (research R9). The refusal text is shown as Watney declining.
    /// </summary>
    public static ApprovalResult Approve(PermissionTable table, string repoPath, ColonyStore store, string actor, long listId, bool confirmedRestOverride)
    {
        ArgumentNullException.ThrowIfNull(store);
        if (!CarolPermissions.MayApprove(table, actor))
        {
            return new(ApprovalOutcome.Refused, [], $"Watney declines: {actor} may not approve Carol's list");
        }

        var view = TrashSection.Build(repoPath, store, store.Clock);
        var latest = CarolEvents.Lists(store).LastOrDefault();
        if (latest?.Id != listId)
        {
            return new(ApprovalOutcome.NotAwaiting, [], "this is not Carol's latest list");
        }

        if (view.ListState == ListState.Stale)
        {
            return new(ApprovalOutcome.Stale, [], "Carol's list is out of date: a fresh list is needed");
        }

        if (view.Beacon is not { Approvable: true } beacon)
        {
            return new(ApprovalOutcome.NotAwaiting, [], "Carol's list is not waiting for approval");
        }

        if (beacon.RestRuleOverrides.Count > 0 && !confirmedRestOverride)
        {
            return new(
                ApprovalOutcome.NeedsConfirmation,
                beacon.RestRuleOverrides,
                "Carol ran less than 48 hours ago; approving overrides her rest rule for: " + string.Join(", ", beacon.RestRuleOverrides));
        }

        var report = new JsonObject
        {
            ["template_version"] = 2,
            ["actor"] = "commander",
            ["agent"] = CarolEvents.Commander,
            ["kind"] = "decision",
            ["place_type"] = CarolEvents.PlaceType,
            ["message"] = "approved Carol's list",
            ["detail"] = new JsonObject
            {
                ["type"] = CarolEvents.ApprovalType,
                ["list_id"] = listId,
                ["remove_count"] = beacon.RemoveCount,
                ["overrides_rest_rule"] = new JsonArray([.. beacon.RestRuleOverrides.Select(n => (JsonNode)JsonValue.Create(n))]),
            },
        };
        return store.Report(report.ToJsonString()) is ReportStored
            ? new(ApprovalOutcome.Recorded, beacon.RestRuleOverrides, "The developer approved Carol's list")
            : throw new InvalidOperationException("the store rejected the approval");
    }
}
