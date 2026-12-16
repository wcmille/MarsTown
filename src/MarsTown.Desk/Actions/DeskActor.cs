using MarsTown.Colony.Permissions;

namespace MarsTown.Desk;

/// <summary>Who acts at the desk: the actor kind the permission table checks, and the name the ticker shows.</summary>
public sealed record DeskActor(Actor Kind, string Name)
{
    public static DeskActor Commander { get; } = new(Actor.Commander, "Commander");

    public static DeskActor Watney { get; } = new(Actor.Watney, "Watney");

    public static DeskActor Agent(string name) => new(Actor.Agent, name);
}
