namespace MarsTown.Presence;

/// <summary>The reports of one anonymous agent, oldest first: one worktree, one name, one instance id (017 D1).</summary>
/// <param name="Name">The lower-case trimmed name; <see cref="AnonymousAgents.NoName"/> for a helper with no usable name.</param>
/// <param name="Display">The name to show: the latest report's name, trimmed; <see cref="AnonymousAgents.Display"/> for none.</param>
/// <param name="InstanceId">The instance id of the reports, or null.</param>
internal sealed record AnonymousGroup(string Name, string Display, string? InstanceId, IReadOnlyList<StoredReport> Reports);

/// <summary>The anonymous agents among the reports (017 FR-001): names with no definition file that are not reserved.</summary>
internal static class AnonymousAgents
{
    /// <summary>The name of a helper with no usable name; also the name the hook gives one.</summary>
    public const string NoName = "anonymous";

    /// <summary>What a helper with no usable name is called.</summary>
    public const string Display = "Anonymous";

    /// <summary>
    /// The anonymous agents of <paramref name="unplaced"/> (reports whose name has no definition file, oldest first).
    /// </summary>
    /// <remarks>
    /// Reserved names (any case, trimmed) are never anonymous. Reports group by worktree (ignoring case), lower-cased
    /// trimmed name and instance id: without an instance id one name in one worktree is one agent (D1). Groups come
    /// in the farm's row order: worktree path ordinal, then name, then instance id (none first).
    /// </remarks>
    public static IReadOnlyList<AnonymousGroup> Groups(IEnumerable<StoredReport> unplaced) =>
    [
        .. unplaced
            .Where(r => !PresenceCalculator.ReservedNames.Contains(r.Agent.Trim()))
            .GroupBy(r => (Worktree: r.WorktreePath.ToUpperInvariant(), Name: NameOf(r), r.InstanceId))
            .Select(g => new AnonymousGroup(g.Key.Name, DisplayOf(g.Last()), g.Key.InstanceId, [.. g]))
            .OrderBy(g => g.Reports[0].WorktreePath, StringComparer.Ordinal)
            .ThenBy(g => g.Name, StringComparer.Ordinal)
            .ThenBy(g => g.InstanceId, StringComparer.Ordinal),
    ];

    private static string NameOf(StoredReport report) => report.Agent.Trim().ToLowerInvariant();

    private static string DisplayOf(StoredReport latest) => NameOf(latest) == NoName ? Display : latest.Agent.Trim();
}
