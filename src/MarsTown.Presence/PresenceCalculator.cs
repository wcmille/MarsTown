using MarsTown.Store;

namespace MarsTown.Presence;

/// <summary>
/// Derives presence from the store's reports, the agent definitions, the place registry and the clock (plan
/// summary, research R1). It reads only and keeps no state (FR-012).
/// </summary>
public sealed class PresenceCalculator(ColonyStore store, IAgentDirectory agents, IPlaceDirectory places, IClock clock)
{
    /// <summary>
    /// One row per agent per worktree where it is awake, ordered by agent then worktree path. An agent awake
    /// nowhere has one sleeping row at its house, with no worktree.
    /// </summary>
    public PresenceSnapshot Snapshot()
    {
        var now = clock.UtcNow;
        var rules = new PresenceRules(PresenceSettings.Read(store), places, now);
        var reports = StoredReport.ReadAll(store, new HistoryFilter { Since = rules.ReadFrom })
            .ToLookup(r => agents.Find(r.Agent)?.Name);
        var rows = new List<PresenceRow>();
        foreach (var agent in agents.All())
        {
            var agentRows = reports[agent.Name]
                .GroupBy(r => r.WorktreePath, StringComparer.OrdinalIgnoreCase)
                .Select(byWorktree => rules.Row(agent, [.. byWorktree]))
                .ToList();
            var awake = agentRows.Where(r => r.State != AgentState.Sleeping).ToList();
            if (awake.Count > 0)
            {
                rows.AddRange(awake);
            }
            else
            {
                rows.Add(PresenceRules.IsCenterOnly(agent) ? rules.AtCenter(agent, []) : Asleep(agent, agentRows.Max(r => r.Since)));
            }
        }

        return new PresenceSnapshot(now, Labeled(rows), []);
    }

    /// <summary>Asleep in the house (FR-004).</summary>
    private static PresenceRow Asleep(AgentDefinition agent, DateTimeOffset? since) =>
        new(agent.Name, null, null, AgentState.Sleeping, null, AtHouse: true, InsideBuilding: false, null, since, Live: false, null, agent.Name);

    /// <summary>Ordered rows; an agent with several rows is labeled with each row's branch (data-model.md <c>label</c>).</summary>
    private static List<PresenceRow> Labeled(List<PresenceRow> rows) =>
    [
        .. rows
            .OrderBy(r => r.Agent, StringComparer.Ordinal)
            .ThenBy(r => r.WorktreePath, StringComparer.Ordinal)
            .Select(r => rows.Count(o => o.Agent == r.Agent) > 1 ? r with { Label = $"{r.Agent} ({r.Branch})" } : r),
    ];
}
