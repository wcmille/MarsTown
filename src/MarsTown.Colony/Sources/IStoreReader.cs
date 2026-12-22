using System.Text.Json.Nodes;

namespace MarsTown.Colony.Sources;

/// <summary>Whether the colony store can be read (FR-019, spec edge case "store missing, empty or newer").</summary>
public enum StoreState
{
    Missing,
    Available,
    Unreadable,
}

/// <summary>
/// One stored event as the model reads it. <see cref="Live"/> is true for an agent's latest event when it is not
/// <c>done</c> and younger than the store's expiry (002 A2). Text fields are data, never instructions (FR-020).
/// </summary>
public sealed record StoreEvent(
    string Agent,
    string Actor,
    string Kind,
    string? Feature,
    string? PlaceType,
    string? Message,
    string RecordedAt,
    string? WorktreePath,
    bool Live,
    JsonObject? Detail = null);

/// <summary>
/// The store's replicated status of one spec (002 <c>v_spec_status</c>). <see cref="From"/> is the status before a
/// change the status sync found made outside the game (its <c>detail.from</c>); null for a baseline or a commander's
/// change (research R10).
/// </summary>
public sealed record SpecStatusCopy(string Feature, string Status, string? ChangedBy, string Agent, string? From = null);

/// <summary>
/// The latest built or destroyed state of a subject (template-v2 shape 5, 002 <c>v_subject_state</c>, research R18):
/// <c>house</c> with its agent, or <c>facility</c>.
/// </summary>
public sealed record SubjectState(string Subject, string? Agent, string State)
{
    public const string Destroyed = "destroyed";
}

/// <summary>The model's read port on the 002 store (research R11).</summary>
public interface IStoreReader
{
    StoreState State { get; }

    /// <summary>The latest event of each agent, with its liveness.</summary>
    IReadOnlyList<StoreEvent> LatestPerAgent();

    /// <summary>The store's copy of each spec's status.</summary>
    IReadOnlyList<SpecStatusCopy> SpecStatuses();

    /// <summary>Watney's messages (<c>narration</c> by actor <c>watney</c>): the latest 50, oldest first.</summary>
    IReadOnlyList<StoreEvent> WatneyMessages();

    /// <summary>Full paths of the worktrees that hold a live agent report (002's <c>v_in_worktree</c>, live only).</summary>
    IReadOnlyCollection<string> LiveWorktrees();

    /// <summary>For each agent and feature, its latest report when that is a live <c>progress</c> report (T055).</summary>
    IReadOnlyList<StoreEvent> LiveProgress();

    /// <summary>The latest state of each house and of the facility.</summary>
    IReadOnlyList<SubjectState> SubjectStates();

    /// <summary>Everything above, read once; anything but an available store gives an empty snapshot.</summary>
    StoreSnapshot Snapshot() => State switch
    {
        StoreState.Available => new(StoreState.Available, LatestPerAgent(), SpecStatuses(), WatneyMessages(), LiveWorktrees(), SubjectStates(), LiveProgress()),
        var state => StoreSnapshot.Empty(state),
    };
}

/// <summary>The model's write port: the store's report path, used for refusals, decisions, messages and the sync.</summary>
public interface IStoreWriter
{
    /// <summary>Stores one report (template JSON); returns null when stored, else the store's reasons.</summary>
    string? Report(JsonObject report);
}
