namespace MarsTown.Colony.Permissions;

/// <summary>Who acts (FR-011). The actor is the caller's claim, not authenticated (research R9).</summary>
public enum Actor
{
    Commander,
    Watney,
    Agent,
}

public static class Actors
{
    public static IReadOnlyList<Actor> All { get; } = [Actor.Commander, Actor.Watney, Actor.Agent];

    /// <summary>The wire name: <c>commander</c>, <c>watney</c> or <c>agent</c>.</summary>
    public static string Name(this Actor actor) => actor switch
    {
        Actor.Commander => "commander",
        Actor.Watney => "watney",
        _ => "agent",
    };

    public static Actor? Parse(string? name) => All.Cast<Actor?>().FirstOrDefault(a => a!.Value.Name() == name);
}
