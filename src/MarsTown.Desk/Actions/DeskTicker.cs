namespace MarsTown.Desk;

/// <summary>The desk's ticker line templates (FR-011, research R9). Text from the store is inserted as data.</summary>
public static class DeskTicker
{
    public const string Watney = "Watney";

    /// <summary>Watney declining: names the actor, the action and, when given, the item (FR-006).</summary>
    public static string Declined(DeskActor actor, string action, string? item, string reason)
    {
        ArgumentNullException.ThrowIfNull(actor);
        var on = item is null ? "" : $" on {item}";
        return $"Watney declined: {actor.Name} may not {action}{on}; {reason}";
    }
}
