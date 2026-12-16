namespace MarsTown.Colony.Model;

/// <summary>An agent, its house and where it is (data-model.md <c>Agent</c>).</summary>
public sealed record AgentInfo(
    string Name,
    bool Known,
    string? House,
    IReadOnlyList<string> WorkplaceTypes,
    string? Place,
    LastReport? LastReport);

/// <summary>The latest store event of an agent.</summary>
public sealed record LastReport(string Kind, string? Feature, string? PlaceType, string RecordedAt, bool Live);
