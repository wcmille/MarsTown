using System.Globalization;
using System.Text.Json.Nodes;
using MarsTown.Store;

namespace MarsTown.Presence;

/// <summary>One presence report read back from the store's history. Its text fields are data only (FR-011).</summary>
internal sealed record StoredReport(
    DateTimeOffset At,
    string WorktreePath,
    string Branch,
    string Agent,
    string Kind,
    string? Feature,
    string? PlaceType,
    bool IsTypedRequest)
{
    public const string Done = "done";
    public const string Question = "question";

    /// <summary>True for a <c>question</c> to the developer: one without <c>detail.request</c> (002 template-v2.md 4.4).</summary>
    public bool IsDeveloperQuestion => Kind == Question && !IsTypedRequest;

    /// <summary>
    /// The reports that move an agent, oldest first: the store's presence kinds and <c>done</c>, as in its views.
    /// </summary>
    public static IReadOnlyList<StoredReport> ReadAll(ColonyStore store, HistoryFilter filter) =>
    [
        .. store.History(filter).Rows
            .Where(row => (string?)row["kind"] is { } kind && (kind == Done || ReportTemplate.PresenceKinds.Contains(kind)))
            .Select(From),
    ];

    /// <summary>A time in the store's format (UTC, ISO 8601).</summary>
    public static DateTimeOffset ParseTime(string time) =>
        DateTimeOffset.Parse(time, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    private static StoredReport From(JsonObject row) => new(
        ParseTime((string)row["recorded_at"]!),
        (string)row["worktree_path"]!,
        (string)row["branch"]!,
        (string)row["agent"]!,
        (string)row["kind"]!,
        (string?)row["feature"],
        (string?)row["place_type"],
        row["detail"] is JsonObject detail && detail.ContainsKey("request"));
}
