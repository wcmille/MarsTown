namespace MarsTown.Scene;

/// <summary>A walk between a place and a house, with the times from the presence row (005 data-model.md).</summary>
public sealed record WalkView(string? From, string? To, string StartedAt, string EndsAt);

/// <summary>
/// One presence row of an agent, read from <c>agents[].presence</c> (feature 005 through 003's contributor hook):
/// its state, the animation to draw (from 005's animation table), its place and whether it is inside a building.
/// </summary>
public sealed record PresenceView(string State, string Animation, string? Place, bool InsideBuilding, WalkView? Walk, string? Label)
{
    /// <summary>The row's worktree path (005 writes <c>worktree_path</c>); 009 finds a Floyd's site by it. Null when absent.</summary>
    public string? WorktreePath { get; init; }

    /// <summary>The row's branch; null when absent.</summary>
    public string? Branch { get; init; }

    /// <summary>True when the row has its agent at work at <paramref name="place"/>: there, neither walking nor asleep.</summary>
    internal bool IsAtWorkAt(string place) => Place == place && Animation is not ("walking" or "sleeping");
}
