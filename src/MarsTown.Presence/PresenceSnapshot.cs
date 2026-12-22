using System.Text.Json.Nodes;
using MarsTown.Store;

namespace MarsTown.Presence;

/// <summary>The agent states (data-model.md <c>AgentState</c>); 003 owns the final list.</summary>
public enum AgentState
{
    Sleeping,
    Walking,
    Working,
    WaitingForDecision,
}

/// <summary>Why an agent walks: in from the house, home after <c>done</c>, or home at expiry.</summary>
public enum WalkReason
{
    Arrival,
    Done,
    Expiry,
}

/// <summary>
/// A walk between a place and the house (data-model.md <c>PresenceRow.walk</c>). <see cref="Reason"/> is not in the
/// data model: the ticker needs it to tell a departure from an expiry (FR-014).
/// </summary>
public sealed record Walk(string? From, string? To, DateTimeOffset StartedAt, DateTimeOffset EndsAt, WalkReason Reason)
{
    /// <summary>The file of the plot the walk starts at (017: an anonymous agent at the farm); null for any other start.</summary>
    public string? FromFile { get; init; }

    /// <summary>The file of the plot the walk ends at (017); null for any other end.</summary>
    public string? ToFile { get; init; }
}

/// <summary>The derived picture of one agent in one worktree (data-model.md <c>PresenceRow</c>).</summary>
public sealed record PresenceRow(
    string Agent,
    string? WorktreePath,
    string? Branch,
    AgentState State,
    string? Place,
    bool AtHouse,
    bool InsideBuilding,
    Walk? Walk,
    DateTimeOffset? Since,
    bool Live,
    string? Note,
    string Label)
{
    /// <summary>True for an anonymous agent (017): no definition file, no house; <see cref="Agent"/> is its lower-case name.</summary>
    public bool Anonymous { get; init; }

    /// <summary>The normalized file whose plot an anonymous agent stands on (017 FR-003); null otherwise.</summary>
    public string? File { get; init; }

    /// <summary>The instance id that tells two anonymous helpers of one name apart (017 D1); null when none.</summary>
    public string? InstanceId { get; init; }

    /// <summary>The state's name in JSON.</summary>
    public static string StateName(AgentState state) => state switch
    {
        AgentState.Sleeping => "sleeping",
        AgentState.Walking => "walking",
        AgentState.Working => "working",
        AgentState.WaitingForDecision => "waiting_for_decision",
        _ => throw new ArgumentOutOfRangeException(nameof(state), state, "no JSON name"),
    };

    public JsonObject ToJson()
    {
        var json = new JsonObject
        {
            ["agent"] = Agent,
            ["worktree_path"] = WorktreePath,
            ["branch"] = Branch,
            ["state"] = StateName(State),
            ["animation"] = AnimationTable.Name(AnimationTable.Default.For(State)),
            ["place"] = Place,
            ["at_house"] = AtHouse,
            ["inside_building"] = InsideBuilding,
            ["walk"] = Walk is null ? null : WalkJson(Walk),
            ["since"] = Since is { } since ? ColonyStore.FormatTime(since) : null,
            ["live"] = Live,
            ["note"] = Note,
            ["label"] = Label,
        };
        if (Anonymous)
        {
            json["anonymous"] = true;
            json["name"] = Agent == AnonymousAgents.NoName ? null : Label;
            Optional(json, "file", File);
            Optional(json, "agent_id", InstanceId);
        }

        return json;
    }

    private static JsonObject WalkJson(Walk walk)
    {
        var json = new JsonObject
        {
            ["from"] = walk.From,
            ["to"] = walk.To,
            ["started_at"] = ColonyStore.FormatTime(walk.StartedAt),
            ["ends_at"] = ColonyStore.FormatTime(walk.EndsAt),
            ["reason"] = walk.Reason.ToString().ToLowerInvariant(),
        };
        Optional(json, "from_file", walk.FromFile);
        Optional(json, "to_file", walk.ToFile);
        return json;
    }

    private static void Optional(JsonObject json, string key, string? value)
    {
        if (value is not null)
        {
            json[key] = value;
        }
    }
}

/// <summary>Every agent's presence at one time (data-model.md <c>PresenceSnapshot</c>), stable and ordered.</summary>
public sealed record PresenceSnapshot(DateTimeOffset At, IReadOnlyList<PresenceRow> Rows, IReadOnlyList<string> Warnings)
{
    public JsonObject ToJson() => new()
    {
        ["at"] = ColonyStore.FormatTime(At),
        ["warnings"] = new JsonArray([.. Warnings.Select(w => JsonValue.Create(w))]),
        ["rows"] = new JsonArray([.. Rows.Select(r => r.ToJson())]),
    };
}
