using MarsTown.Presence;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>
/// The agents of the presence scenarios: Hodor builds features, Picard has only the colony center, Wright has the
/// farm and the architecture place, Floyd's alien attack site is not on the map yet. Any other name has no file.
/// </summary>
public sealed class FakeAgentDirectory : IAgentDirectory
{
    public static readonly AgentDefinition Hodor = new("Hodor", "house:Hodor", ["construction-site"]);
    public static readonly AgentDefinition Picard = new("Picard", "house:Picard", ["colony-center"]);
    public static readonly AgentDefinition Wright = new("Wright", "house:Wright", ["farm", "architecture-place"]);
    public static readonly AgentDefinition Floyd = new("Floyd", "house:Floyd", ["alien-attack-site"]);

    private readonly List<AgentDefinition> agents;

    public FakeAgentDirectory(params AgentDefinition[] agents) =>
        this.agents = agents.Length > 0 ? [.. agents] : [Floyd, Hodor, Picard, Wright];

    public AgentDefinition? Find(string agentName) =>
        agents.FirstOrDefault(a => string.Equals(a.Name, agentName, StringComparison.Ordinal));

    public IReadOnlyList<AgentDefinition> All() => agents;
}

/// <summary>
/// The map of the presence scenarios: construction sites (buildings) for every feature, generic for a feature with
/// no spec; the colony center and the farm (outdoors); the architecture place (a building). The alien attack site
/// is not on the map.
/// </summary>
public sealed class FakePlaceDirectory : IPlaceDirectory
{
    public static readonly IReadOnlySet<string> FeaturesWithSpecs =
        new HashSet<string>(StringComparer.Ordinal) { "004-map-ui-shell", "005-agent-presence" };

    public PlaceRef? Resolve(string placeType, string? feature) => placeType switch
    {
        "construction-site" when feature is not null =>
            new PlaceRef(placeType, $"{placeType}:{feature}", IsGeneric: !FeaturesWithSpecs.Contains(feature), IsBuilding: FeaturesWithSpecs.Contains(feature)),
        "colony-center" or "farm" => new PlaceRef(placeType, placeType, IsGeneric: false, IsBuilding: false),
        "architecture-place" => new PlaceRef(placeType, placeType, IsGeneric: false, IsBuilding: true),
        _ => null,
    };
}

/// <summary>A scenario for presence: the 002 harness (fixture repo, test clock) plus the fake directories.</summary>
public sealed class PresenceScenario : IDisposable
{
    public const string Feature004 = "004-map-ui-shell";
    public const string Feature005 = "005-agent-presence";

    public PresenceScenario(params string[] worktrees) => Script = new ScenarioScript(worktrees);

    public ScenarioScript Script { get; }

    public TestClock Clock => Script.Clock;

    public FakeAgentDirectory Agents { get; init; } = new();

    public FakePlaceDirectory Places { get; } = new();

    /// <summary>Reports through the store from <paramref name="worktree"/>; fails unless the report is stored.</summary>
    public void Report(string worktree, string agent, string kind = "started", string? feature = null, string? placeType = null, string? message = null, string? detailJson = null)
    {
        var result = Script.Report(worktree, Reports.Make(agent: agent, kind: kind, feature: feature, placeType: placeType, message: message, detailJson: detailJson));
        Assert.True((string?)result["status"] == "stored", result.ToJsonString());
    }

    /// <summary>Path of <paramref name="worktree"/> as a JSON string body, for expected snapshots.</summary>
    public string PathOf(string worktree) => Script.Repo.PathOf(worktree);

    public void Dispose() => Script.Dispose();
}
