using System.Text.Json.Nodes;

namespace MarsTown.Desk;

/// <summary>
/// The answer to a desk action (data-model.md ActionResult, contracts/desk-actions.md): its status, the reason, and
/// the ticker line it gives, with the line's source (the commander, Watney or the named agent, FR-011).
/// </summary>
public sealed record DeskResult(string Status, string? Reason, string Source, string Ticker)
{
    public const string Done = "done";
    public const string Unchanged = "unchanged";
    public const string Refused = "refused";
    public const string Rejected = "rejected";
    public const string NeedsConfirmation = "needs_confirmation";

    /// <summary>The event id the action stored, when it stored a question, an answer or a decision.</summary>
    public long? EventId { get; init; }

    public JsonObject ToJson() => new()
    {
        ["status"] = Status,
        ["reason"] = Reason,
        ["source"] = Source,
        ["ticker"] = Ticker,
    };
}
