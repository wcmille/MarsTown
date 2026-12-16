namespace MarsTown.Colony.Sources;

/// <summary>One <c>specs/*/</c> folder as read from disk (data-model.md <c>SpecFolder</c>).</summary>
public sealed record SpecFolder(string Id, string? SpecText, bool HasPlan, string? TasksText);

/// <summary>A spec's status: Draft or Planned, the raw text, and a warning code when the line is missing or odd.</summary>
public sealed record StatusLine(string Status, string? Text, string? WarningCode);

/// <summary>Task lines done and not done.</summary>
public sealed record TaskCounts(int Done, int Remaining)
{
    public int Total => Done + Remaining;
}

/// <summary>
/// One agent definition file. <see cref="Name"/> is null when the front matter has no name;
/// <see cref="WorkplaceTypes"/> is null when the file has no <c>Workplace:</c> line.
/// </summary>
public sealed record AgentDefinition(string RelativePath, string? Name, IReadOnlyList<string>? WorkplaceTypes);

/// <summary>
/// What git says about the opened folder (data-model.md <c>GitState</c>). Paths are full and normalized;
/// <see cref="DefaultBranch"/> is <c>main</c>, else <c>master</c>, else null; <see cref="Merged"/> holds the local
/// branches merged into the default branch.
/// </summary>
public sealed record GitState(
    bool IsRepository,
    string? TopLevel,
    string? CurrentBranch,
    IReadOnlyList<WorktreeEntry> Worktrees,
    IReadOnlyList<BranchEntry> Branches,
    string? DefaultBranch,
    IReadOnlySet<string> Merged)
{
    public static GitState NotARepository { get; } = new(false, null, null, [], [], null, new HashSet<string>());
}

/// <summary>
/// One entry of <c>git worktree list</c>: its path, its branch (null when detached), whether its folder is gone,
/// its head commit, and its lock reason ("locked" when locked without one; null when not locked).
/// </summary>
public sealed record WorktreeEntry(string Path, string? Branch, bool Prunable, string? Head = null, string? Locked = null);

/// <summary>A local branch and the commit at its tip.</summary>
public sealed record BranchEntry(string Name, string Tip);

/// <summary>Everything the deriver reads; the deriver itself does no input or output.</summary>
public sealed record ColonySources(
    IReadOnlyList<SpecFolder> Specs,
    IReadOnlyList<AgentDefinition> Agents,
    GitState Git,
    StoreSnapshot Store);

/// <summary>What the model read from the store (data-model.md <c>StoreSnapshot</c>); empty unless available.</summary>
public sealed record StoreSnapshot(
    StoreState State,
    IReadOnlyList<StoreEvent> LatestPerAgent,
    IReadOnlyList<SpecStatusCopy> SpecStatuses,
    IReadOnlyList<StoreEvent> Messages,
    IReadOnlyCollection<string> LiveWorktrees,
    IReadOnlyList<SubjectState> SubjectStates,
    IReadOnlyList<StoreEvent> LiveProgress)
{
    public static StoreSnapshot Empty(StoreState state) => new(state, [], [], [], [], [], []);

    /// <summary>Reads the store once; anything but an available store gives an empty snapshot.</summary>
    public static StoreSnapshot Read(IStoreReader? store) => store?.State switch
    {
        StoreState.Available => new(StoreState.Available, store.LatestPerAgent(), store.SpecStatuses(), store.WatneyMessages(), store.LiveWorktrees(), store.SubjectStates(), store.LiveProgress()),
        { } state => Empty(state),
        null => Empty(StoreState.Missing),
    };
}
