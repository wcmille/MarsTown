using System.Globalization;
using MarsTown.Colony.Permissions;
using MarsTown.Colony.Sources;
using MarsTown.Store;

namespace MarsTown.Desk;

/// <summary>
/// The desk's actions (contracts/desk-actions.md), the single entry the panel and tests call. Every action checks
/// 003's permission table (and its optional gate) first; a refusal goes through 003's <see cref="ActionService"/>,
/// which records it as Watney's <c>decision</c>, and changes nothing else (FR-005, FR-006, research R5). The desk
/// never runs git.
/// </summary>
public sealed class DeskActions(string folder, ColonyStore store, PermissionTable table, IClock clock)
{
    public IActionGate? Gate { get; init; }

    public DeskResult MarkPlanned(DeskActor actor, string feature, bool confirmed) =>
        Guard(DeskPermissions.MarkPlanned, actor, feature, feature) ?? throw Owed("T018");

    public DeskResult BackToDraft(DeskActor actor, string feature, bool confirmed) =>
        Guard(DeskPermissions.BackToDraft, actor, feature, feature) ?? throw Owed("T018");

    public DeskResult AskQuestion(DeskActor actor, string text, string? feature = null) =>
        Guard(DeskPermissions.AskQuestion, actor, feature, null) ?? throw Owed("T020");

    public DeskResult AnswerQuestion(DeskActor actor, long questionId, string text) =>
        Guard(DeskPermissions.AnswerQuestion, actor, null, Question(questionId)) ?? throw Owed("T020");

    public DeskResult ApproveMerge(DeskActor actor, long requestId, string? reason, bool confirmed) =>
        Guard(DeskPermissions.ApproveMerge, actor, null, Request(requestId)) ?? throw Owed("T022");

    public DeskResult RejectMerge(DeskActor actor, long requestId, string? reason, bool confirmed) =>
        Guard(DeskPermissions.RejectMerge, actor, null, Request(requestId)) ?? throw Owed("T022");

    public DeskResult DeferMerge(DeskActor actor, long requestId, string? reason, bool confirmed) =>
        Guard(DeskPermissions.DeferMerge, actor, null, Request(requestId)) ?? throw Owed("T022");

    private static string Question(long id) => $"question {id.ToString(CultureInfo.InvariantCulture)}";

    private static string Request(long id) => $"merge request {id.ToString(CultureInfo.InvariantCulture)}";

    /// <summary>
    /// Null when <paramref name="actor"/> may take <paramref name="action"/>; otherwise 003 records the refusal and the
    /// answer is Watney declining.
    /// </summary>
    private DeskResult? Guard(string action, DeskActor actor, string? feature, string? item)
    {
        var row = table.Find(action) ?? throw new InvalidOperationException($"action '{action}' is not in the permission table; call DeskPermissions.Register");
        if (Gate?.Check(action, actor.Kind, feature) is null && row.Allows(actor.Kind))
        {
            return null;
        }

        var service = new ActionService(table, folder, new StoreReader(store), new StoreWriter(store), clock) { Gate = Gate };
        var refused = service.Act(new ActionRequest(action, actor.Kind.Name(), feature));
        var reason = refused.Reason ?? row.RefusalReason;
        return new DeskResult(DeskResult.Refused, reason, DeskTicker.Watney, DeskTicker.Declined(actor, action, item, reason));
    }

    private static NotImplementedException Owed(string task) => new($"the allowed path of this action is built by 006 {task}");
}
