namespace MarsTown.Scene;

/// <summary>A walk between a place and a house, with the times from the presence row (005 data-model.md).</summary>
public sealed record WalkView(string? From, string? To, string StartedAt, string EndsAt)
{
    /// <summary>The file of the plot the walk starts at (017 <c>walk.from_file</c>); null when the start is no plot.</summary>
    public string? FromFile { get; init; }

    /// <summary>The file of the plot the walk ends at (017 <c>walk.to_file</c>); null when the end is no plot.</summary>
    public string? ToFile { get; init; }
}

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

    /// <summary>An anonymous agent's name, for hover text only (017 <c>name</c>); null for none and for named rows.</summary>
    public string? Name { get; init; }

    /// <summary>The file whose plot an anonymous agent stands on (017 <c>file</c>); null otherwise.</summary>
    public string? File { get; init; }

    /// <summary>What the row's animation means on the map and how it is drawn.</summary>
    internal AnimationLook AnimationLook => AnimationLook.Of(Animation);

    /// <summary>True when the row has its agent at work at <paramref name="place"/>: there, neither walking nor asleep.</summary>
    internal bool IsAtWorkAt(string place) => Place == place && AnimationLook.Stands;
}
