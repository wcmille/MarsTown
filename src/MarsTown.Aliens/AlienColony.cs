namespace MarsTown.Aliens;

/// <summary>
/// The aliens of every worktree, ordered by their first event, Floyd's hunt state, the worktrees whose game test run
/// is unreadable, and the tests of the active aliens (data-model.md AlienColony).
/// </summary>
public sealed record AlienColony(
    IReadOnlyList<Alien> Aliens,
    FloydState Floyd,
    IReadOnlyList<WorktreeKey> StaleWorktrees,
    IReadOnlySet<string> TrackedTests)
{
    public static AlienColony Empty { get; } = new([], FloydState.Home, [], new HashSet<string>(StringComparer.Ordinal));

    /// <summary>The number the site's label shows: open and wounded aliens.</summary>
    public int OpenWoundedCount => Aliens.Count(a => a.IsActive);
}
