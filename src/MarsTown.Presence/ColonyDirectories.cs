using MarsTown.Colony.Model;
using MarsTown.Colony.Registry;
using MarsTown.Colony.Sources;

namespace MarsTown.Presence;

/// <summary>
/// The agents of 003's derived colony as presence sees them: each agent with a definition file, its house and its
/// workplace types (task T002's interface, implemented here over 003's <see cref="AgentInfo"/>). Names match as
/// 003 matches them, ignoring case.
/// </summary>
public sealed class ColonyAgentDirectory(ColonyModel colony) : IAgentDirectory
{
    private readonly List<AgentDefinition> agents =
    [
        .. colony.Agents
            .Where(a => a.Known)
            .Select(a => new AgentDefinition(a.Name, a.House, [.. a.WorkplaceTypes.Select(WorkplaceLine.Normalize)])),
    ];

    public AgentDefinition? Find(string agentName) =>
        agents.FirstOrDefault(a => string.Equals(a.Name, agentName, StringComparison.OrdinalIgnoreCase));

    public IReadOnlyList<AgentDefinition> All() => agents;
}

/// <summary>
/// The places of 003's derived colony as presence sees them. A construction site is the building of a feature with
/// a spec (found by folder name or number, as 003 finds it), or the generic spot of a feature with none (research
/// R10). Any other registry type is a place whose id is the type, as 003 names it; a type outside the registry is
/// not on the map. Only construction sites are buildings so far.
/// </summary>
public sealed class ColonyPlaceDirectory(ColonyModel colony) : IPlaceDirectory
{
    public PlaceRef? Resolve(string placeType, string? feature)
    {
        if (placeType == PlaceTypes.ConstructionSite)
        {
            if (feature is null)
            {
                return null;
            }

            return Building(feature) is { } found
                ? new PlaceRef(placeType, $"{placeType}:{found.Id}", IsGeneric: false, IsBuilding: true)
                : new PlaceRef(placeType, $"{placeType}:{feature}", IsGeneric: true, IsBuilding: false);
        }

        if (placeType == PlaceTypes.AuditOffice && feature is not null)
        {
            // Scrooge audits at the building of the feature he names; the audit office is the fallback (014 FR-012).
            return Building(feature) is { } found
                ? new PlaceRef(placeType, $"{PlaceTypes.ConstructionSite}:{found.Id}", IsGeneric: false, IsBuilding: true)
                : new PlaceRef(placeType, placeType, IsGeneric: true, IsBuilding: false);
        }

        return PlaceTypes.IsKnown(placeType) && placeType != PlaceTypes.House
            ? new PlaceRef(placeType, placeType, IsGeneric: false, IsBuilding: false)
            : null;
    }

    /// <summary>The feature with a spec named by folder name or number, as 003 finds it; null when none.</summary>
    private Feature? Building(string feature) =>
        colony.Features.FirstOrDefault(f => f.Id == feature) ?? colony.Features.FirstOrDefault(f => SpecReader.Names(f.Id, feature));
}
