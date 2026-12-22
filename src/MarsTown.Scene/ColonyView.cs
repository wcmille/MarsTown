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
    double Progress)
{
    /// <summary>The done count an agent reported before the merge (003 T055), or null; merged tasks stay <see cref="TasksDone"/>.</summary>
    public int? TasksTentativeDone { get; init; }
}

/// <summary>One named agent: its house id (null for none) and its place id (null for none).</summary>
public sealed record AgentView(string Name, string? House, string? Place)
{
    /// <summary>The agent's presence rows (feature 005); empty when the colony JSON has none.</summary>
    public EquatableArray<PresenceView> Presence { get; init; } = [];

    /// <summary>The agent's workplace types (003 <c>workplace_types</c>); a listed office type puts the office on the map (014 FR-010).</summary>
    public EquatableArray<string> WorkplaceTypes { get; init; } = [];
}

/// <summary>One open finding of Scrooge as a place lists it (014 <c>places[].findings</c>); its text is data.</summary>
public sealed record FindingView(string Id, string Title, bool NeedsDecision);

/// <summary>The open findings a place lists (014 FR-013), in the order the colony JSON gives them.</summary>
public sealed record PlaceFindingsView(string PlaceId, EquatableArray<FindingView> Findings);

/// <summary>
/// One beacon of 006's desk section (<c>desk.beacons[]</c>): its kind, the place it floats over, its label, its count
/// and how many of its items need a decision (014: Scrooge's findings).
/// </summary>
public sealed record BeaconView(string Kind, string Place, string Label, int Count, int NeedsDecision);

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
    /// <summary>What the map's banner and Watney's ticker line say for an empty colony.</summary>
    internal const string EmptyColonyText = "The colony is empty.";

    public static ColonyView Empty { get; } = new(0, [], [], [], [], null);

    /// <summary>The time the presence rows were derived at (<c>presence_at</c>), used to place walking agents; null when absent.</summary>
    public string? PresenceAt { get; init; }

    /// <summary>The alien sites (feature 009's <c>aliens</c> section); null when absent or malformed, so nothing of it is drawn.</summary>
    public AlienSitesView? Alien { get; init; }

    /// <summary>The places that list open findings (014 <c>places[].findings</c>); empty when none does.</summary>
    public EquatableArray<PlaceFindingsView> Findings { get; init; } = [];

    /// <summary>The beacons of things waiting on the developer (006 <c>desk.beacons[]</c>), in registration order; empty when none.</summary>
    public EquatableArray<BeaconView> Beacons { get; init; } = [];

    /// <summary>The anonymous agents' rows (017 <c>anonymous_presence</c>), drawn as red figures with no house; empty when absent.</summary>
    public EquatableArray<PresenceView> Anonymous { get; init; } = [];

    /// <summary>No features and no agents: only the data core is drawn.</summary>
    public bool IsEmptyColony => Features.Count == 0 && Agents.Count == 0;
}
