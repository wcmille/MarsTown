using MarsTown.Presence;
using MarsTown.Store.Tests.Scenarios.Presence;

namespace MarsTown.Store.Tests.Floyd;

/// <summary>What one presence snapshot costs, counted: definition lookups and database connections.</summary>
public sealed class PresenceSnapshotCostTests
{
    /// <summary>The scenario agents, counting each <see cref="IAgentDirectory.Find"/>.</summary>
    private sealed class CountingDirectory(IAgentDirectory inner) : IAgentDirectory
    {
        public int Finds { get; private set; }

        public AgentDefinition? Find(string agentName)
        {
            Finds++;
            return inner.Find(agentName);
        }

        public IReadOnlyList<AgentDefinition> All() => inner.All();
    }

    [Fact]
    public void A_snapshot_looks_up_each_reporting_name_once_however_many_reports_it_has()
    {
        using var s = new PresenceScenario("W1");
        for (var i = 0; i < 6; i++)
        {
            s.Report("W1", "Hodor", kind: "progress", feature: PresenceScenario.Feature004);
        }

        s.Report("W1", "HODOR", kind: "progress", feature: PresenceScenario.Feature004);
        s.Report("W1", "HODOR", kind: "progress", feature: PresenceScenario.Feature004);
        s.Report("W1", "helper", kind: "progress", feature: PresenceScenario.Feature004);
        s.Report("W1", "helper", kind: "progress", feature: PresenceScenario.Feature004);
        s.Clock.Advance(TimeSpan.FromMinutes(1));
        var agents = new CountingDirectory(s.Agents);

        var snapshot = new PresenceCalculator(s.Script.Store("main"), agents, s.Places, s.Clock).Snapshot();

        Assert.Equal(3, agents.Finds);
        var hodor = Assert.Single(snapshot.Rows, r => r.Agent == "Hodor");
        Assert.Equal(AgentState.Working, hodor.State);
        Assert.Single(snapshot.Rows, r => r.Anonymous && r.Agent == "helper");
    }
}
