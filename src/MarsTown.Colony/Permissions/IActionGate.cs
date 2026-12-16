namespace MarsTown.Colony.Permissions;

/// <summary>
/// An optional check asked before the permission table (research R16; used by feature 013). It can only refuse:
/// it returns the reason, or null to leave the decision to the table.
/// </summary>
public interface IActionGate
{
    string? Check(string action, Actor actor, string? feature);
}
