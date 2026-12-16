namespace MarsTown.Colony.Permissions;

/// <summary>
/// One row of the permission table: an action, the actors allowed to do it, the reason given to the others, and,
/// for an action whose work belongs to a later feature, which one (the action then answers <c>unavailable</c>).
/// </summary>
public sealed record GameAction(string Name, IReadOnlyList<Actor> Allowed, string RefusalReason, string? OwnedBy = null)
{
    public bool Allows(Actor actor) => Allowed.Contains(actor);
}
