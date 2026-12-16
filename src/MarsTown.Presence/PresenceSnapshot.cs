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

/// <summary>A walk between a place and the house (data-model.md <c>PresenceRow.walk</c>).</summary>
public sealed record Walk(string? From, string? To, DateTimeOffset StartedAt, DateTimeOffset EndsAt);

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
    /// <summary>The state's name in JSON.</summary>
    public static string StateName(AgentState state) => state switch
    {
        AgentState.Sleeping => "sleeping",
        AgentState.Walking => "walking",
        AgentState.Working => "working",
        AgentState.WaitingForDecision => "waiting_for_decision",
        _ => throw new ArgumentOutOfRangeException(nameof(state), state, "no JSON name"),
    };

    public JsonObject ToJson() => new()
    {
        ["agent"] = Agent,
        ["worktree_path"] = WorktreePath,
        ["branch"] = Branch,
        ["state"] = StateName(State),
        ["place"] = Place,
        ["at_house"] = AtHouse,
        ["inside_building"] = InsideBuilding,
        ["walk"] = Walk is null
            ? null
            : new JsonObject
            {
                ["from"] = Walk.From,
                ["to"] = Walk.To,
                ["started_at"] = ColonyStore.FormatTime(Walk.StartedAt),
                ["ends_at"] = ColonyStore.FormatTime(Walk.EndsAt),
            },
        ["since"] = Since is { } since ? ColonyStore.FormatTime(since) : null,
        ["live"] = Live,
        ["note"] = Note,
        ["label"] = Label,
    };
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
