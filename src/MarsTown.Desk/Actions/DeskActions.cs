using System.Globalization;
using System.Text.Json.Nodes;
using MarsTown.Colony;
using MarsTown.Colony.Model;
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

    /// <summary>
    /// Marks a Draft spec Planned (FR-003): permission, then the spec and its status line must exist, then confirmation;
    /// 003's <see cref="ActionService"/> edits the line (left uncommitted) and stores the <c>spec_status</c> event.
    /// </summary>
    public DeskResult MarkPlanned(DeskActor actor, string feature, bool confirmed)
    {
        ArgumentNullException.ThrowIfNull(actor);
        var (id, early) = StatusChange(DeskPermissions.MarkPlanned, actor, feature, FeatureStatus.Planned, confirmed, spec => $"mark {spec} Planned");
        if (early is not null)
        {
            return early;
        }

        var marked = Service().Act(new ActionRequest(DeskPermissions.MarkPlanned, actor.Kind.Name(), id));
        if (marked.Status != Colony.Permissions.ActionResult.Done)
        {
            throw new InvalidOperationException($"003 did not mark {id} Planned: {marked.Status} {marked.Reason}");
        }
        return new DeskResult(DeskResult.Done, null, actor.Name, $"{actor.Name} marked {id} Planned");
    }

    /// <summary>
    /// Moves a Planned spec back to Draft (FR-013): as Mark Planned, then the line reads Draft (left uncommitted), a
    /// <c>spec_status</c> event keeps the store in step and a <c>decision</c> with choice <c>back_to_draft</c> records it.
    /// The file is edited first; when the edit fails nothing is stored (research R4).
    /// </summary>
    public DeskResult BackToDraft(DeskActor actor, string feature, bool confirmed)
    {
        ArgumentNullException.ThrowIfNull(actor);
        var (id, early) = StatusChange(DeskPermissions.BackToDraft, actor, feature, FeatureStatus.Draft, confirmed, spec => $"move {spec} back to Draft");
        if (early is not null)
        {
            return early;
        }

        var edit = SpecStatusEditor.SetStatus(folder, id, actor.Kind, FeatureStatus.Draft);
        if (edit.RefusedReason is { } refusedReason)
        {
            return new DeskResult(DeskResult.Refused, refusedReason, DeskTicker.Watney, DeskTicker.Declined(actor, DeskPermissions.BackToDraft, id, refusedReason));
        }
        Store(new JsonObject
        {
            ["template_version"] = 1,
            ["actor"] = "commander",
            ["agent"] = "Commander",
            ["kind"] = "spec_status",
            ["feature"] = id,
            ["detail"] = new JsonObject { ["status"] = FeatureStatus.Draft, ["changed_by"] = "commander", ["changed_at"] = ColonyStore.FormatTime(clock.UtcNow) },
        });
        Store(Choice(id, new JsonObject { ["choice"] = "back_to_draft", ["subject"] = id }, null));
        return new DeskResult(DeskResult.Done, null, actor.Name, $"{actor.Name} moved {id} back to Draft");
    }

    /// <summary>
    /// An agent (or the commander) asks the developer a question (FR-007): a <c>question</c> event without
    /// <c>detail.request</c>; its event id is the question id. The text is stored as data and never acted on (FR-012).
    /// </summary>
    public DeskResult AskQuestion(DeskActor actor, string text, string? feature = null)
    {
        ArgumentNullException.ThrowIfNull(actor);
        if (Guard(DeskPermissions.AskQuestion, actor, feature, null) is { } refused)
        {
            return refused;
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            return Rejected(actor, "a question needs text");
        }

        var report = new JsonObject
        {
            ["template_version"] = 2,
            ["actor"] = actor.Kind.Name(),
            ["agent"] = actor.Name,
            ["kind"] = "question",
        };
        if (feature is not null)
        {
            report["feature"] = feature;
        }

        report["message"] = text;
        return Record(actor, report, "question", null, $"{actor.Name} asked the developer a question");
    }

    /// <summary>
    /// The commander answers an open question (FR-007): an <c>answer</c> event with <c>question_id</c>, the text in
    /// <c>message</c>. The first answer wins; the store refuses a second one as already handled (research R3).
    /// </summary>
    public DeskResult AnswerQuestion(DeskActor actor, long questionId, string text)
    {
        ArgumentNullException.ThrowIfNull(actor);
        if (Guard(DeskPermissions.AnswerQuestion, actor, null, Question(questionId)) is { } refused)
        {
            return refused;
        }

        var question = store.History(new HistoryFilter { Kind = "question", EventIds = [questionId] }).Rows
            .FirstOrDefault(r => r["detail"]?["request"] is null);
        if (question is null)
        {
            return Rejected(actor, $"{Question(questionId)} is unknown");
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            return Rejected(actor, "an answer needs text");
        }

        var answer = new JsonObject
        {
            ["template_version"] = 2,
            ["actor"] = "commander",
            ["agent"] = "Commander",
            ["kind"] = "answer",
            ["message"] = text,
            ["detail"] = new JsonObject { ["question_id"] = questionId },
        };
        return Record(actor, answer, "answer", Question(questionId), $"{actor.Name} answered {(string?)question["agent"]}'s question");
    }

    /// <summary>Records the commander's approval of Picard's merge request; Picard merges, the game never does (FR-004).</summary>
    public DeskResult ApproveMerge(DeskActor actor, long requestId, string? reason, bool confirmed) =>
        DecideMerge(MergeChoice.Approve, actor, requestId, reason, confirmed);

    /// <summary>Records a rejection; the reason, if any, is the decision's message, for Picard.</summary>
    public DeskResult RejectMerge(DeskActor actor, long requestId, string? reason, bool confirmed) =>
        DecideMerge(MergeChoice.Reject, actor, requestId, reason, confirmed);

    /// <summary>Records a deferral: not actionable, the item stays on the beacon marked deferred.</summary>
    public DeskResult DeferMerge(DeskActor actor, long requestId, string? reason, bool confirmed) =>
        DecideMerge(MergeChoice.Defer, actor, requestId, reason, confirmed);

    /// <summary>
    /// One merge choice: its row in the permission table, its <c>decision.choice</c>, and the words the ticker puts
    /// between the actor and the branch.
    /// </summary>
    private sealed record MergeChoice(string Action, string Choice, string Done)
    {
        public static MergeChoice Approve { get; } = new(DeskPermissions.ApproveMerge, "approve", "approved merging");

        public static MergeChoice Reject { get; } = new(DeskPermissions.RejectMerge, "reject", "rejected");

        public static MergeChoice Defer { get; } = new(DeskPermissions.DeferMerge, "defer", "deferred");
    }

    /// <summary>
    /// A merge choice (data-model.md <c>decision.choice</c>, <c>decision.request_id</c>): permission, the request must
    /// be a pending merge request, confirmation, then a <c>decision</c> event. Only a decision is stored; the desk runs
    /// no git (SC-004). The store's first-wins trigger refuses a second approve or reject (research R3).
    /// </summary>
    private DeskResult DecideMerge(MergeChoice merge, DeskActor actor, long requestId, string? reason, bool confirmed)
    {
        ArgumentNullException.ThrowIfNull(actor);
        if (Guard(merge.Action, actor, null, Request(requestId)) is { } refused)
        {
            return refused;
        }

        var request = store.History(new HistoryFilter { Kind = "decision_request", EventIds = [requestId] }).Rows
            .FirstOrDefault(r => (string?)r["detail"]?["subject_kind"] == "merge");
        if (request is null)
        {
            return Rejected(actor, $"{Request(requestId)} is unknown");
        }

        if (!store.PendingDecisions().Rows.Any(r => r["event_id"]!.GetValue<long>() == requestId))
        {
            return Rejected(actor, $"{Request(requestId)} is already handled");
        }

        var branch = (string?)request["detail"]?["subject"] ?? string.Empty;
        if (!confirmed)
        {
            return Confirm(actor, $"{merge.Choice} the merge of {branch}? This records a decision for Picard to act on; the game never merges.");
        }

        var decision = Choice(null, new JsonObject { ["choice"] = merge.Choice, ["request_id"] = requestId }, reason);
        return Record(actor, decision, "decision", Request(requestId), $"{actor.Name} {merge.Done} {branch}");
    }

    /// <summary>
    /// The last step of each deed that stores a report: when the store takes <paramref name="report"/> the deed is Done
    /// with the ticker line <paramref name="done"/> and the stored event id. When the store refuses it, the reason is
    /// "<paramref name="item"/> is already handled" if the store says so (first recorded wins; never for a null item),
    /// else the store's reasons for refusing the <paramref name="what"/>.
    /// </summary>
    private DeskResult Record(DeskActor actor, JsonObject report, string what, string? item, string done)
    {
        var (id, rejected) = TryStore(report);
        if (id is not null)
        {
            return new DeskResult(DeskResult.Done, null, actor.Name, done) { EventId = id };
        }

        return Rejected(actor, item is not null && Handled(rejected) ? $"{item} is already handled" : $"the store refused the {what}: {rejected}");
    }

    /// <summary>
    /// The spec folder named by <paramref name="feature"/> and its status (Draft or Planned as the model reads it);
    /// the status is null when the spec has no status line; the whole answer is null when there is no such spec.
    /// </summary>
    private (string Id, string? Status)? Spec(string feature)
    {
        var id = SpecReader.FindFolder(folder, feature);
        if (id is null)
        {
            return null;
        }

        var line = SpecReader.ParseStatus(SpecReader.ReadSpec(folder, id));
        return (id, line.WarningCode == SpecReader.StatusMissing ? null : line.Status);
    }

    /// <summary>
    /// The steps Mark Planned and Back to Draft share before either changes a spec: permission, the spec and its status
    /// line must exist, the spec must not already be at <paramref name="target"/>, then confirmation, asked as
    /// "<paramref name="ask"/>? Its status line changes to ...". The answer is the spec folder and, when the action stops
    /// here, its result; a null result means go on.
    /// </summary>
    private (string Id, DeskResult? Early) StatusChange(string action, DeskActor actor, string feature, string target, bool confirmed, Func<string, string> ask)
    {
        if (Guard(action, actor, feature, feature) is { } refused)
        {
            return (feature, refused);
        }

        if (SpecCheck(actor, feature) is { } invalid)
        {
            return (feature, invalid);
        }

        var (id, status) = Spec(feature)!.Value;

        if (status == target)
        {
            return (id, new DeskResult(DeskResult.Unchanged, $"{id} is already {target}", actor.Name, $"{id} was already {target}"));
        }

        return (id, confirmed ? null : Confirm(actor, $"{ask(id)}? Its status line changes to {target}; Picard commits it."));
    }

    /// <summary>The rejection for a spec that does not exist or has no status line; null when it can be edited.</summary>
    private DeskResult? SpecCheck(DeskActor actor, string feature) => Spec(feature) switch
    {
        null => Rejected(actor, $"spec {feature} does not exist"),
        (var id, null) => Rejected(actor, $"{SpecLayout.RelativeSpecFile(id)} has no **Status**: line"),
        _ => null,
    };

    /// <summary>A commander's choice (template v2 <c>decision</c> shape 2); <paramref name="reason"/> is the message.</summary>
    private static JsonObject Choice(string? feature, JsonObject detail, string? reason)
    {
        var report = new JsonObject { ["template_version"] = 2, ["actor"] = "commander", ["agent"] = "Commander", ["kind"] = "decision" };
        if (feature is not null)
        {
            report["feature"] = feature;
        }

        if (!string.IsNullOrWhiteSpace(reason))
        {
            report["message"] = reason;
        }

        report["detail"] = detail;
        return report;
    }

    /// <summary>Stores one report through the store's report path; returns its event id, or the store's reasons.</summary>
    private (long? Id, string? Rejected) TryStore(JsonObject report) => store.Report(report.ToJsonString()) switch
    {
        ReportStored stored => (stored.EventId, null),
        ReportRejected rejected => (null, string.Join("; ", rejected.Reasons.Select(r => r.Message))),
        var other => (null, other.ToJson().ToJsonString()),
    };

    private long Store(JsonObject report) =>
        TryStore(report) is (long id, _) ? id : throw new InvalidOperationException($"the store rejected the desk's {report["kind"]} report");

    /// <summary>True when the store refused a report because its item was already decided (first recorded wins).</summary>
    private static bool Handled(string? rejected) => rejected?.Contains("already handled", StringComparison.Ordinal) == true;

    private static DeskResult Rejected(DeskActor actor, string reason) => new(DeskResult.Rejected, reason, actor.Name, $"{actor.Name} could not act: {reason}");

    private static DeskResult Confirm(DeskActor actor, string question) => new(DeskResult.NeedsConfirmation, question, actor.Name, string.Empty);

    private ActionService Service() => new(table, folder, new StoreReader(store), new StoreWriter(store), clock) { Gate = Gate };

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

        var refused = Service().Act(new ActionRequest(action, actor.Kind.Name(), feature));
        var reason = refused.Reason ?? row.RefusalReason;
        return new DeskResult(DeskResult.Refused, reason, DeskTicker.Watney, DeskTicker.Declined(actor, action, item, reason));
    }
}
