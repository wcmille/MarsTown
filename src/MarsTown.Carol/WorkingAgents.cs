using MarsTown.Colony.Registry;
using MarsTown.Store;

namespace MarsTown.Carol;

/// <summary>Who is working now, sorted by name, and the worktree each one reports from (full path, case ignored).</summary>
public sealed record Working(IReadOnlyList<string> Agents, IReadOnlyDictionary<string, string> ByWorktree)
{
    public static Working Nobody { get; } = new([], new Dictionary<string, string>());

    /// <summary>The working agent whose latest report names <paramref name="path"/>, or null.</summary>
    public string? In(string? path) => path is not null && ByWorktree.TryGetValue(RepositoryLocator.NormalizePath(path), out var agent) ? agent : null;
}

/// <summary>
/// Reads the working agents from the store (research R7, D6): an agent works when its latest report in some worktree
/// is not <c>done</c> and younger than the expiry, and its latest report of all is not <c>done</c>. Picard (always at
/// the colony center), Carol herself, Watney and the reserved names do not count; agents with no live report sleep.
/// </summary>
public static class WorkingAgents
{
    private static readonly string[] NotCounted = ["Picard", CarolEvents.Carol];

    public static Working Read(ColonyStore store)
    {
        ArgumentNullException.ThrowIfNull(store);
        // The store holds "floyd" (the hook lowercases) and "Floyd" as two agents; the latest event of either spelling counts.
        var finished = store.AgentsNow().Rows
            .GroupBy(r => r["agent"]!.GetValue<string>(), StringComparer.OrdinalIgnoreCase)
            .Where(g => g.MaxBy(r => r["event_id"]!.GetValue<long>())!["kind"]?.GetValue<string>() == "done")
            .Select(g => g.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var live = store.InWorktree(null).Rows
            .Select(r => (Agent: r["agent"]!.GetValue<string>(), Path: RepositoryLocator.NormalizePath(r["worktree_path"]!.GetValue<string>())))
            .Where(r => Counts(r.Agent) && !finished.Contains(r.Agent))
            .ToList();
        var byWorktree = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (agent, path) in live.OrderBy(r => r.Agent, StringComparer.Ordinal))
        {
            byWorktree.TryAdd(path, agent);
        }

        return new Working([.. live.Select(r => r.Agent).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.Ordinal)], byWorktree);
    }

    private static bool Counts(string agent) =>
        !ReservedNames.IsReserved(agent) && !NotCounted.Contains(agent, StringComparer.OrdinalIgnoreCase);
}
