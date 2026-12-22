using System.Globalization;
using System.Text.Json.Nodes;
using MarsTown.Store;

namespace MarsTown.Presence;

/// <summary>One presence report read back from the store's history. Its text fields are data only (FR-011).</summary>
internal sealed record StoredReport(
    long Id,
    DateTimeOffset At,
    string WorktreePath,
    string Branch,
    string Agent,
    string Kind,
    string? Feature,
    string? PlaceType,
    bool IsTypedRequest)
{
    /// <summary>The report's <c>detail.file</c> when it is a string (017 data-model); data only, never opened.</summary>
    public string? File { get; init; }

    /// <summary>The report's <c>detail.agent_id</c> when it is 1 to 64 characters of <c>[A-Za-z0-9_-]</c> (017 D1).</summary>
    public string? InstanceId { get; init; }

    public const string Done = "done";
    public const string Question = "question";
    public const string Answer = "answer";

    /// <summary>True for a <c>question</c> to the developer: one without <c>detail.request</c> (002 template-v2.md 4.4).</summary>
    public bool IsDeveloperQuestion => Kind == Question && !IsTypedRequest;

    /// <summary>
    /// The reports that move an agent, oldest first: the store's presence kinds and <c>done</c>, as in its views.
    /// </summary>
    public static IReadOnlyList<StoredReport> ReadAll(ColonyStore store, HistoryFilter filter) => Moving(store.History(filter));

    /// <summary>As <see cref="ReadAll(ColonyStore, HistoryFilter)"/>, on the connection of <paramref name="reads"/>.</summary>
    public static IReadOnlyList<StoredReport> ReadAll(StoreReads reads, HistoryFilter filter) => Moving(reads.History(filter));

    private static List<StoredReport> Moving(QueryResult history) =>
    [
        .. history.Rows
            .Where(row => (string?)row["kind"] is { } kind && (kind == Done || ReportTemplate.PresenceKinds.Contains(kind)))
            .Select(From),
    ];

    /// <summary>A time in the store's format (UTC, ISO 8601).</summary>
    public static DateTimeOffset ParseTime(string time) =>
        DateTimeOffset.Parse(time, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    /// <summary>
    /// The time each question was answered, by question id: the developer's <c>answer</c> events (002
    /// template-v2.md 4.5) recorded at or after <paramref name="since"/>.
    /// </summary>
    public static IReadOnlyDictionary<long, DateTimeOffset> Answers(StoreReads reads, DateTimeOffset since)
    {
        var answers = new Dictionary<long, DateTimeOffset>();
        foreach (var row in reads.History(new HistoryFilter { Kind = Answer, Since = since }).Rows)
        {
            if (row["detail"]?["question_id"]?.GetValue<long>() is { } questionId)
            {
                answers.TryAdd(questionId, ParseTime((string)row["recorded_at"]!));
            }
        }

        return answers;
    }

    private static StoredReport From(JsonObject row) => new StoredReport(
        (long)row["event_id"]!,
        ParseTime((string)row["recorded_at"]!),
        (string)row["worktree_path"]!,
        (string)row["branch"]!,
        (string)row["agent"]!,
        (string)row["kind"]!,
        (string?)row["feature"],
        (string?)row["place_type"],
        row["detail"] is JsonObject detail && detail.ContainsKey("request"))
    {
        File = Text(row["detail"], "file"),
        InstanceId = Text(row["detail"], "agent_id") is { } id && IsInstanceId(id) ? id : null,
    };

    /// <summary>The string at <paramref name="key"/> of a <c>detail</c> object; null when it is absent or not a string.</summary>
    private static string? Text(JsonNode? detail, string key) =>
        detail is JsonObject o && o[key] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    /// <summary>1 to 64 characters of <c>[A-Za-z0-9_-]</c> (017 contract).</summary>
    private static bool IsInstanceId(string id) =>
        id.Length is > 0 and <= 64 && id.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-');
}
