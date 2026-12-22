using System.Text.Json.Nodes;
using MarsTown.Colony.Contributors;
using MarsTown.Store;

namespace MarsTown.Presence;

/// <summary>
/// Adds presence to 003's colony JSON through its contributor hook (research P5): <c>agents[].presence</c>, the
/// agent's presence rows, and the top-level <c>presence_at</c>, the snapshot time (contracts/presence-library.md); and
/// the anonymous agents' rows as the top-level <c>anonymous_presence</c>, absent when there are none (017 contracts/).
/// 003's own <c>agents[].place</c> stays as it is.
/// </summary>
public sealed class PresenceContributor(ColonyStore store, IClock clock) : IColonyContributor
{
    public const string PresenceField = "presence";
    public const string PresenceAtKey = "presence_at";
    public const string AnonymousPresenceKey = "anonymous_presence";

    public string Name => "presence";

    /// <summary>The snapshot of the latest contribution, for the map's ticker (task T016); null before the first.</summary>
    public PresenceSnapshot? LastSnapshot { get; private set; }

    public void Contribute(ColonyContext context, ColonyExtensions extensions)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(extensions);
        var agents = new ColonyAgentDirectory(context.Colony);
        var snapshot = new PresenceCalculator(store, agents, new ColonyPlaceDirectory(context.Colony), clock).Snapshot();
        foreach (var agent in agents.All())
        {
            var rows = snapshot.Rows.Where(r => !r.Anonymous && r.Agent == agent.Name).Select(r => (JsonNode)r.ToJson()).ToArray();
            if (rows.Length > 0)
            {
                extensions.SetAgentField(agent.Name, PresenceField, new JsonArray(rows));
            }
        }

        extensions.SetTopLevel(PresenceAtKey, ColonyStore.FormatTime(snapshot.At));
        var anonymous = snapshot.Rows.Where(r => r.Anonymous).Select(r => (JsonNode)r.ToJson()).ToArray();
        if (anonymous.Length > 0)
        {
            extensions.SetTopLevel(AnonymousPresenceKey, new JsonArray(anonymous));
        }

        LastSnapshot = snapshot;
    }
}
