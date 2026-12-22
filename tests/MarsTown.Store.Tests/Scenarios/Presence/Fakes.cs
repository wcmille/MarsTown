using System.Text.Json.Nodes;
using MarsTown.Presence;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>
/// The agents of the presence scenarios: Hodor builds features, Picard has only the colony center, Wright has the
/// farm and the research facility, Floyd's alien attack site is not on the map yet. Any other name has no file and
/// reports as an anonymous agent (017). Names match ignoring case, as <see cref="ColonyAgentDirectory"/> matches them.
/// </summary>
public sealed class FakeAgentDirectory : IAgentDirectory
{
    public static readonly AgentDefinition Hodor = new("Hodor", "house:Hodor", ["construction-site"]);
    public static readonly AgentDefinition Picard = new("Picard", "house:Picard", ["colony-center"]);
    public static readonly AgentDefinition Newton = new("Newton", "house:Newton", ["colony-center"]);
    public static readonly AgentDefinition Wright = new("Wright", "house:Wright", ["farm", "research-facility"]);
    public static readonly AgentDefinition Floyd = new("Floyd", "house:Floyd", ["alien-attack-site"]);

    private readonly List<AgentDefinition> agents;

    public FakeAgentDirectory(params AgentDefinition[] agents) =>
        this.agents = agents.Length > 0 ? [.. agents] : [Floyd, Hodor, Picard, Wright];

    public AgentDefinition? Find(string agentName) =>
        agents.FirstOrDefault(a => string.Equals(a.Name, agentName, StringComparison.OrdinalIgnoreCase));

    public IReadOnlyList<AgentDefinition> All() => agents;
}

/// <summary>
/// The map of the presence scenarios: construction sites (buildings) for every feature, generic for a feature with
/// no spec; the colony center and the farm (outdoors); the research facility (a building). The alien attack site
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
        "research-facility" => new PlaceRef(placeType, placeType, IsGeneric: false, IsBuilding: true),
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

    public string PathOf(string worktree) => Script.Repo.PathOf(worktree);

    public PresenceCalculator Calculator(string worktree = "main") => new(Script.Store(worktree), Agents, Places, Clock);

    public JsonObject Snapshot() => Calculator().Snapshot().ToJson();

    /// <summary>Compares <paramref name="actual"/> with the expected JSON, where "{W1}" stands for that worktree's path.</summary>
    public void Expect(string expectedTemplate, JsonNode? actual) => Script.Expect(expectedTemplate, actual);

    /// <summary>The snapshot row of <paramref name="agent"/>; fails unless there is exactly one.</summary>
    public JsonNode Row(string agent) =>
        Assert.Single(Snapshot()["rows"]!.AsArray(), r => (string?)r!["agent"] == agent)!;

    public void SetWalkSeconds(string value)
    {
        using var db = Script.OpenDatabase();
        DirectSql.Execute(db, $"INSERT OR REPLACE INTO settings (key, value) VALUES ('walk_seconds', '{value}');");
    }

    public void Dispose() => Script.Dispose();
}
