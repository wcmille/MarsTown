using System.Globalization;
using System.Text.Json.Nodes;
using MarsTown.Colony.Sources;
using MarsTown.Store;

namespace MarsTown.Colony.Permissions;

/// <summary>
/// An <c>act</c> call: the action, the claimed actor, and the feature or text the action needs. <see cref="Input"/> is
/// the whole act input, for a later feature's handler that needs more fields.
/// </summary>
public sealed record ActionRequest(string Action, string Actor, string? Feature = null, string? Text = null, JsonObject? Input = null);

/// <summary>The answer to an <c>act</c> call (contracts/marstown-cli.md). <see cref="Reason"/> is the refusal reason or the unavailable message.</summary>
public sealed record ActionResult(string Status, string Action, string Actor, string? Feature, string? Reason)
{
    public const string Done = "done";
    public const string Unavailable = "unavailable";
    public const string Refused = "refused";

    /// <summary>A refusal is Watney declining on the commander's behalf.</summary>
    public string? By => Status == Refused ? "Watney" : null;

    public JsonObject ToJson() => Status switch
    {
        Refused => new() { ["status"] = Status, ["by"] = By, ["action"] = Action, ["actor"] = Actor, ["reason"] = Reason },
        Unavailable => new() { ["status"] = Status, ["action"] = Action, ["message"] = Reason },
        _ => WithReason(Feature is null ? new() { ["status"] = Status, ["action"] = Action } : new() { ["status"] = Status, ["action"] = Action, ["feature"] = Feature }),
    };

    /// <summary>A handler's answer (feature 6) can carry a reason, such as the confirmation question.</summary>
    private JsonObject WithReason(JsonObject json)
    {
        if (Reason is not null)
        {
            json["reason"] = Reason;
        }

        return json;
    }
}

/// <summary>The action, the actor or the input is not one the game knows; the message lists the known ones.</summary>
public sealed class ActionInputException(string message) : Exception(message);

/// <summary>
/// Runs actions under the permission table (FR-011, FR-012): a refusal changes nothing but is recorded as a
/// <c>decision</c> event by Watney (research R8); an allowed action is done or answers <c>unavailable</c>.
/// </summary>
public sealed class ActionService(PermissionTable table, string folder, IStoreReader reader, IStoreWriter writer, IClock clock)
{
    public PermissionTable Table { get; } = table;

    /// <summary>Asked before the table; it can refuse but never allow what the table refuses.</summary>
    public IActionGate? Gate { get; init; }

    /// <summary>
    /// Handlers of later features' rows (research R15): asked, after the table allows the actor, instead of answering
    /// <c>unavailable</c>. A handler never runs for a refused actor.
    /// </summary>
    public IReadOnlyDictionary<string, Func<ActionRequest, ActionResult>>? Handlers { get; init; }

    /// <exception cref="ActionInputException">Unknown action or actor, or missing input.</exception>
    public ActionResult Act(ActionRequest request)
    {
        var action = Table.Find(request.Action)
            ?? throw new ActionInputException($"unknown action '{request.Action}'; known actions: {string.Join(", ", Table.Actions.Select(a => a.Name))}");
        var actor = Actors.Parse(request.Actor)
            ?? throw new ActionInputException($"unknown actor '{request.Actor}'; known actors: {string.Join(", ", Actors.All.Select(a => a.Name()))}");
        if (Gate?.Check(action.Name, actor, request.Feature) is { } gateReason)
        {
            return Refuse(action.Name, actor, request.Feature, gateReason);
        }

        if (!action.Allows(actor))
        {
            return Refuse(action.Name, actor, request.Feature, action.RefusalReason);
        }

        if (action.OwnedBy is not null && Handlers?.GetValueOrDefault(action.Name) is { } handle)
        {
            return handle(request);
        }

        if (action.OwnedBy is { } owner)
        {
            return new ActionResult(ActionResult.Unavailable, action.Name, actor.Name(), request.Feature, $"defined by {owner}");
        }

        return action.Name switch
        {
            PermissionTable.MarkPlanned => MarkPlanned(actor, Required(request.Feature, action.Name, "feature")),
            PermissionTable.Say => Say(actor, Required(request.Text, action.Name, "text")),
            _ => SyncStatus(actor),
        };
    }

    /// <summary>Runs the status sync (any actor may, FR-014).</summary>
    public ActionResult SyncStatus(Actor actor)
    {
        new StatusSync(folder, reader, writer, clock).Run();
        return new ActionResult(ActionResult.Done, PermissionTable.SyncStatus, actor.Name(), null, null);
    }

    private ActionResult MarkPlanned(Actor actor, string feature)
    {
        var now = clock.UtcNow;
        var edit = SpecStatusEditor.SetStatus(folder, feature, actor, $"Planned ({now.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)})");
        if (edit.RefusedReason is { } reason)
        {
            return Refuse(PermissionTable.MarkPlanned, actor, edit.Feature, reason);
        }

        Write(new JsonObject
        {
            ["template_version"] = 1,
            ["actor"] = "commander",
            ["agent"] = "Commander",
            ["kind"] = "spec_status",
            ["feature"] = edit.Feature,
            ["detail"] = new JsonObject { ["status"] = "Planned", ["changed_by"] = "commander", ["changed_at"] = ColonyStore.FormatTime(now) },
        });
        return new ActionResult(ActionResult.Done, PermissionTable.MarkPlanned, actor.Name(), edit.Feature, null);
    }

    private ActionResult Say(Actor actor, string text)
    {
        Write(new JsonObject
        {
            ["template_version"] = 1,
            ["actor"] = "watney",
            ["agent"] = "Watney",
            ["kind"] = "narration",
            ["message"] = text,
        });
        return new ActionResult(ActionResult.Done, PermissionTable.Say, actor.Name(), null, null);
    }

    /// <summary>Records the refusal as Watney's <c>decision</c> (research R8) and changes nothing else.</summary>
    private ActionResult Refuse(string action, Actor actor, string? feature, string reason)
    {
        var report = new JsonObject
        {
            ["template_version"] = 1,
            ["actor"] = "watney",
            ["agent"] = "Watney",
            ["kind"] = "decision",
        };
        if (!string.IsNullOrWhiteSpace(feature))
        {
            report["feature"] = feature;
        }

        report["detail"] = new JsonObject { ["refused"] = true, ["action"] = action, ["actor"] = actor.Name(), ["reason"] = reason };
        Write(report);
        return new ActionResult(ActionResult.Refused, action, actor.Name(), feature, reason);
    }

    private void Write(JsonObject report)
    {
        if (writer.Report(report) is { } rejected)
        {
            throw new InvalidOperationException($"the store rejected the {report["kind"]} report: {rejected}");
        }
    }

    private static string Required(string? value, string action, string field) =>
        string.IsNullOrWhiteSpace(value) ? throw new ActionInputException($"action '{action}' needs '{field}'") : value;
}
