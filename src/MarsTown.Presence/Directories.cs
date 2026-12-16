namespace MarsTown.Presence;

// Feature 003 (colony model) is not built on this branch, so presence defines the two small interfaces of
// specs/005-agent-presence/contracts/presence-library.md, which 003 implements as thin adapters over its agent
// info and place registry (plan "Interfaces with 003 and 004"). Differences from the contract are noted where
// they occur.

/// <summary>An agent's definition file as presence needs it: name, house and the types of its workplaces.</summary>
/// <param name="Name">The agent's name, as reports spell it.</param>
/// <param name="House">The id of the agent's house, where it sleeps; null when it has none yet.</param>
/// <param name="WorkplaceTypes">The normalized types of its <c>Workplace:</c> line (contracts/workplace-line.md).</param>
public sealed record AgentDefinition(string Name, string? House, IReadOnlyList<string> WorkplaceTypes);

/// <summary>
/// A place on the map. <see cref="IsBuilding"/> is not in the contract: it tells presence whether an agent working
/// there is inside a building, which 004 draws with the roof cutaway (FR-003, data-model.md <c>inside_building</c>).
/// </summary>
/// <param name="Type">The registry type name, for example <c>construction-site</c>.</param>
/// <param name="Id">The place id, for example <c>construction-site:004-map-ui-shell</c>.</param>
/// <param name="IsGeneric">True for the generic work spot of a feature with no spec (research R10).</param>
/// <param name="IsBuilding">True when an agent at the place is inside a building.</param>
public sealed record PlaceRef(string Type, string Id, bool IsGeneric, bool IsBuilding);

/// <summary>The agent definitions (implemented by 003).</summary>
public interface IAgentDirectory
{
    /// <summary>The definition of <paramref name="agentName"/>, or null when it has no definition file.</summary>
    AgentDefinition? Find(string agentName);

    IReadOnlyList<AgentDefinition> All();
}

/// <summary>The place registry (implemented by 003).</summary>
public interface IPlaceDirectory
{
    /// <summary>The place of <paramref name="placeType"/> for <paramref name="feature"/>; null when the map does not have that type yet.</summary>
    PlaceRef? Resolve(string placeType, string? feature);
}
