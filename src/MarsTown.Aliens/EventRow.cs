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
    JsonObject? Detail);
