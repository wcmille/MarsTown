using System.Text.Json.Nodes;

namespace MarsTown.Aliens;

/// <summary>One stored event read back from the colony store, with its detail parsed (data-model.md EventRow).</summary>
public sealed record EventRow(
    long Id,
    string RecordedAt,
    string WorktreePath,
    string Branch,
    int TemplateVersion,
    string Actor,
    string Agent,
    string Kind,
    string? Feature,
    string? Message,
    JsonObject? Detail)
{
    /// <summary>A <c>test_result</c> of the game's own run (<c>detail.source</c> <c>game</c>).</summary>
    internal bool IsGameRun => Text(Detail, "source") == "game";

    /// <summary>A test run that could not be read (<c>detail.outcome</c> <c>unreadable</c>).</summary>
    internal bool IsUnreadable => Text(Detail, "outcome") == "unreadable";

    /// <summary>The field <paramref name="name"/> of <paramref name="node"/> when it is a JSON string; otherwise null.</summary>
    internal static string? Text(JsonObject? node, string name) =>
        node?[name] is JsonValue value && value.TryGetValue(out string? text) ? text : null;
}
