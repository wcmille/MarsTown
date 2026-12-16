namespace MarsTown.Scene;

/// <summary>One feature (spec) as the scene reads it from 003's colony JSON.</summary>
public sealed record FeatureView(
    string? Id,
    int? Number,
    string? Name,
    string? Status,
    bool? StatusSynced,
    string? Stage,
    int TasksDone,
    int TasksRemaining,
    bool PlaceholderHeight,
    double Progress);

/// <summary>One named agent: its house id (null for none) and its place id (null for none).</summary>
public sealed record AgentView(string Name, string? House, string? Place);

/// <summary>One warning from the model.</summary>
public sealed record WarningView(string? Code, string? Subject, string? Message);

/// <summary>The tolerant projection of the colony JSON the scene is built from (data-model.md ColonyView).</summary>
public sealed record ColonyView(
    int ModelVersion,
    IReadOnlyList<FeatureView> Features,
    IReadOnlyList<AgentView> Agents,
    IReadOnlyList<WarningView> Warnings,
    IReadOnlyList<string> ObjectKinds,
    string? Refusal)
{
    public static ColonyView Empty { get; } = new(0, [], [], [], [], null);

    /// <summary>No features and no agents: only the data core is drawn.</summary>
    public bool IsEmptyColony => Features.Count == 0 && Agents.Count == 0;
}
