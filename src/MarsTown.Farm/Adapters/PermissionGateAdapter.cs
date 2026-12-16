using MarsTown.Colony.Permissions;

namespace MarsTown.Farm.Adapters;

/// <summary>
/// The gate over feature 3's permission table: asks <see cref="ActionService.Act"/>, which records a refusal once as
/// Watney's decision. Give it a service without a <c>start-new-day</c> handler: an allowed request then answers
/// <c>unavailable</c> ("defined by feature 8"), which here means allowed.
/// </summary>
public sealed class PermissionGateAdapter(ActionService actions) : IPermissionGate
{
    public ActionService Actions { get; } = actions;

    public GateResult Check(string actor, string actionId)
    {
        try
        {
            var result = Actions.Act(new ActionRequest(actionId, actor));
            return result.Status == ActionResult.Refused ? GateResult.Refuse(result.Reason ?? $"{actor} may not {actionId}") : GateResult.Allow;
        }
        catch (ActionInputException e)
        {
            return GateResult.Refuse(e.Message);
        }
    }
}
