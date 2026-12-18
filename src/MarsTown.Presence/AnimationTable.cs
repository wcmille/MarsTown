namespace MarsTown.Presence;

/// <summary>The placeholder animations, drawn by code until the sprite pipeline (feature 012).</summary>
public enum AnimationId
{
    Sleeping,
    Walking,
    Welding,
    StandingWithQuestionMark,
}

/// <summary>The one mapping from agent state to animation (FR-007, research R7).</summary>
public sealed class AnimationTable(IReadOnlyDictionary<AgentState, AnimationId> entries)
{
    /// <summary>Sleeping sleeps, walking walks, working welds, waiting stands with a question mark (data-model.md).</summary>
    public static AnimationTable Default { get; } = new(new Dictionary<AgentState, AnimationId>
    {
        [AgentState.Sleeping] = AnimationId.Sleeping,
        [AgentState.Walking] = AnimationId.Walking,
        [AgentState.Working] = AnimationId.Welding,
        [AgentState.WaitingForDecision] = AnimationId.StandingWithQuestionMark,
    });

    public IReadOnlyDictionary<AgentState, AnimationId> Entries { get; } = entries;

    /// <summary>The animation's name in the colony JSON, which the map draws by (lowercase words joined by underscores).</summary>
    public static string Name(AnimationId animation) => animation switch
    {
        AnimationId.Sleeping => "sleeping",
        AnimationId.Walking => "walking",
        AnimationId.Welding => "welding",
        AnimationId.StandingWithQuestionMark => "standing_with_question_mark",
        _ => throw new ArgumentOutOfRangeException(nameof(animation), animation, "no JSON name"),
    };

    /// <summary>The frames of an animation's cycle (005 FR-007, FR-024): walking steps through 4, the others hold one pose.</summary>
    public static int Frames(AnimationId animation) => animation == AnimationId.Walking ? 4 : 1;

    /// <summary>The states that have no entry, in enum order.</summary>
    public IReadOnlyList<AgentState> MissingStates() => [.. Enum.GetValues<AgentState>().Where(state => !Entries.ContainsKey(state))];

    /// <summary>The animation of <paramref name="state"/>; an error naming the state when the table has none.</summary>
    public AnimationId For(AgentState state) =>
        Entries.TryGetValue(state, out var animation)
            ? animation
            : throw new KeyNotFoundException($"the animation table has no entry for state {state}");
}
