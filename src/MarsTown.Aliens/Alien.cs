namespace MarsTown.Aliens;

/// <summary>An alien's state (data-model.md state transitions).</summary>
public enum AlienState
{
    Open,
    Wounded,
    Dead,
    ClosedLost,
}

/// <summary>Floyd's triage of an alien's bug (018): high (1), medium (2), low (3), or unknown when nobody has triaged it.</summary>
public enum AlienPriority
{
    Unknown,
    High,
    Medium,
    Low,
}

/// <summary>Where an alien came from: a bug in Floyd's report, or a failing test with no alien yet.</summary>
public enum AlienSource
{
    FloydReport,
    FailingTest,
}

/// <summary>A worktree and its branch: aliens never cross it (FR-011). The path is compared ignoring case (FR-017).</summary>
public sealed record WorktreeKey(string WorktreePath, string Branch)
{
    public bool Equals(WorktreeKey? other) =>
        other is not null && SamePath(WorktreePath, other.WorktreePath) && string.Equals(Branch, other.Branch, StringComparison.Ordinal);

    public override int GetHashCode() => HashCode.Combine(StringComparer.OrdinalIgnoreCase.GetHashCode(WorktreePath), Branch);

    /// <summary>True when two worktree paths are the same path: compared ignoring case (FR-017).</summary>
    internal static bool SamePath(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}

/// <summary>One step of an alien's history: the state it entered, the event that moved it and when.</summary>
public sealed record AlienEvent(AlienState State, long EventId, string RecordedAt);

/// <summary>
/// One open bug as the projection derives it (data-model.md Alien). <c>FixCommit</c> is the commit of the green result
/// that killed it (US6); <c>Priority</c> is Floyd's triage of its bug (018), unknown until a report gives one.
/// </summary>
public sealed record Alien(
    string Id,
    WorktreeKey Worktree,
    AlienSource Source,
    string? BugId,
    string? Description,
    string? Test,
    AlienState State,
    string? Previous,
    bool Stale,
    IReadOnlyList<AlienEvent> History,
    string? FixCommit = null,
    AlienPriority Priority = AlienPriority.Unknown)
{
    /// <summary>Open or wounded: still fighting.</summary>
    public bool IsActive => State is AlienState.Open or AlienState.Wounded;
}
