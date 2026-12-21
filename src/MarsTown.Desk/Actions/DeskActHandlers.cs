using System.Text.Json.Nodes;
using MarsTown.Colony.Permissions;

namespace MarsTown.Desk;

/// <summary>
/// The desk's handlers for 003's <c>act</c> (the <c>marstown act</c> command), one per desk row that 003 leaves to
/// feature 6 (<c>mark-planned</c> stays 003's own). Act input fields: <c>feature</c>, <c>text</c>, <c>question_id</c>,
/// <c>request_id</c>, <c>reason</c>, <c>confirmed</c> (default false) and, for an agent, <c>agent</c> (its name).
/// </summary>
public static class DeskActHandlers
{
    public static IReadOnlyDictionary<string, Func<ActionRequest, ActionResult>> For(DeskActions desk)
    {
        ArgumentNullException.ThrowIfNull(desk);
        return new Dictionary<string, Func<ActionRequest, ActionResult>>
        {
            [DeskPermissions.BackToDraft] = r => Answer(r, desk.BackToDraft(Actor(r), Required(r.Feature, r, "feature"), Confirmed(r))),
            [DeskPermissions.AskQuestion] = r => Answer(r, desk.AskQuestion(Actor(r), Required(r.Text, r, "text"), r.Feature)),
            [DeskPermissions.AnswerQuestion] = r => Answer(r, desk.AnswerQuestion(Actor(r), Id(r, "question_id"), Required(r.Text, r, "text"))),
            [DeskPermissions.ApproveMerge] = r => Answer(r, desk.ApproveMerge(Actor(r), Id(r, "request_id"), Reason(r), Confirmed(r))),
            [DeskPermissions.RejectMerge] = r => Answer(r, desk.RejectMerge(Actor(r), Id(r, "request_id"), Reason(r), Confirmed(r))),
            [DeskPermissions.DeferMerge] = r => Answer(r, desk.DeferMerge(Actor(r), Id(r, "request_id"), Reason(r), Confirmed(r))),
        };
    }

    private static ActionResult Answer(ActionRequest r, DeskResult result) => new(result.Status, r.Action, r.Actor, r.Feature, result.Reason);

    /// <exception cref="ActionInputException">An agent without its name, or an unknown actor.</exception>
    private static DeskActor Actor(ActionRequest r) => Actors.Parse(r.Actor) switch
    {
        Colony.Permissions.Actor.Commander => DeskActor.Commander,
        Colony.Permissions.Actor.Watney => DeskActor.Watney,
        Colony.Permissions.Actor.Agent => DeskActor.Agent(Required(Text(r, "agent"), r, "agent")),
        _ => throw new ActionInputException($"unknown actor '{r.Actor}'"),
    };

    private static bool Confirmed(ActionRequest r) => r.Input?["confirmed"] is JsonValue v && v.TryGetValue<bool>(out var b) && b;

    private static string? Reason(ActionRequest r) => Text(r, "reason");

    private static long Id(ActionRequest r, string field) =>
        r.Input?[field] is JsonValue v && v.TryGetValue<long>(out var id) ? id : throw new ActionInputException($"action '{r.Action}' needs '{field}' (a number)");

    private static string? Text(ActionRequest r, string field) => r.Input?[field] is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    private static string Required(string? value, ActionRequest r, string field) =>
        string.IsNullOrWhiteSpace(value) ? throw new ActionInputException($"action '{r.Action}' needs '{field}'") : value;
}
