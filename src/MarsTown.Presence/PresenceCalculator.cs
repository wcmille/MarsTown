using MarsTown.Store;

namespace MarsTown.Presence;

/// <summary>
/// Derives presence from the store's reports, the agent definitions, the place registry and the clock (plan
/// summary, research R1). It reads only and keeps no state (FR-012).
/// </summary>
public sealed class PresenceCalculator(ColonyStore store, IAgentDirectory agents, IPlaceDirectory places, IClock clock)
{
    /// <summary>One row per agent per worktree, ordered by agent then worktree path.</summary>
    public PresenceSnapshot Snapshot()
    {
        var now = clock.UtcNow;
        var rules = new PresenceRules(PresenceSettings.Read(store), places, now);
        var rows = new List<PresenceRow>();
        foreach (var byAgent in StoredReport.ReadAll(store, new HistoryFilter()).GroupBy(r => r.Agent, StringComparer.Ordinal))
        {
            if (agents.Find(byAgent.Key) is not { } agent)
            {
                continue;
            }

            foreach (var byWorktree in byAgent.GroupBy(r => r.WorktreePath, StringComparer.OrdinalIgnoreCase))
            {
                rows.Add(rules.Row(agent, [.. byWorktree]));
            }
        }

        return new PresenceSnapshot(now, Labeled(rows), []);
    }

    /// <summary>Ordered rows; an agent with several rows is labeled with each row's branch (data-model.md <c>label</c>).</summary>
    private static List<PresenceRow> Labeled(List<PresenceRow> rows) =>
    [
        .. rows
            .OrderBy(r => r.Agent, StringComparer.Ordinal)
            .ThenBy(r => r.WorktreePath, StringComparer.Ordinal)
            .Select(r => rows.Count(o => o.Agent == r.Agent) > 1 ? r with { Label = $"{r.Agent} ({r.Branch})" } : r),
    ];
}
