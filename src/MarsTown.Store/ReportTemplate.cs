namespace MarsTown.Store;

/// <summary>
/// The report template, version 1 (data-model.md, contracts/report-template-v1.schema.json).
/// The SQL triggers in schema.sql enforce the same rules with the same messages.
/// </summary>
public static class ReportTemplate
{
    public const int MaxReportBytes = 65536;
    public const int MaxAgentLength = 64;
    public const int MaxFeatureLength = 128;
    public const int MaxPlaceTypeLength = 64;
    public const int MaxMessageLength = 2000;

    /// <summary>Template versions this tool knows.</summary>
    public static readonly IReadOnlyList<int> Versions = [1];

    public static int LatestVersion => Versions[^1];

    /// <summary>The top-level fields, in template order.</summary>
    public static readonly IReadOnlyList<string> Fields =
        ["template_version", "actor", "agent", "kind", "feature", "place_type", "message", "detail"];

    public static readonly IReadOnlyList<string> RequiredFields = ["template_version", "actor", "agent", "kind"];

    public static readonly IReadOnlyList<string> Actors = ["commander", "watney", "agent"];

    public static readonly IReadOnlyList<string> Kinds =
        ["started", "progress", "done", "question", "bug_found", "decision", "narration", "spec_status"];

    /// <summary>Kinds that put an agent on a feature or in a worktree; <c>done</c> takes it off (data-model.md, plan A8).</summary>
    public static readonly IReadOnlyList<string> PresenceKinds = ["started", "progress", "question", "bug_found", "decision"];

    public static readonly IReadOnlyList<string> SpecStatuses = ["Draft", "Planned"];
}
