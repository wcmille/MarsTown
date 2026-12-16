using System.Text.Json.Nodes;
using MarsTown.Store;

namespace MarsTown.Colony.Sources;

/// <summary>
/// Reads the 002 colony store through its query API (research R11). An agent's latest event is live when the store's
/// own in-worktree answer (not <c>done</c>, younger than the store's expiry, by the store's clock) holds that same
/// event. A store whose file is missing reads as missing; one that cannot be read, or that holds rows of a newer
/// template version, reads as unreadable.
/// </summary>
public sealed class StoreReader(ColonyStore store) : IStoreReader
{
    public const int MessageLimit = 50;
    private const string WatneyAgent = "Watney";

    public StoreState State
    {
        get
        {
            if (!File.Exists(store.Repository.DatabasePath))
            {
                return StoreState.Missing;
            }

            try
            {
                return store.AgentsNow().Skipped.Count == 0 ? StoreState.Available : StoreState.Unreadable;
            }
            catch (StoreException)
            {
                return StoreState.Unreadable;
            }
        }
    }

    public IReadOnlyList<StoreEvent> LatestPerAgent()
    {
        var live = store.InWorktree(null).Rows
            .Select(r => (Agent: Text(r, "agent"), At: Text(r, "last_report_at"), Path: Text(r, "worktree_path")))
            .ToHashSet();
        return
        [
            .. store.AgentsNow().Rows.Select(r => EventOf(r, Text(r, "kind") != "done"
                && live.Contains((Text(r, "agent"), Text(r, "recorded_at"), Text(r, "worktree_path"))))),
        ];
    }

    /// <summary>The <c>v_spec_status</c> rows; for a copy written by the status sync, its <c>detail.from</c> from the history.</summary>
    public IReadOnlyList<SpecStatusCopy> SpecStatuses() =>
    [
        .. store.SpecStatus(null).Rows.Select(r =>
        {
            var feature = Text(r, "feature") ?? string.Empty;
            var agent = Text(r, "agent") ?? string.Empty;
            return new SpecStatusCopy(feature, Text(r, "status") ?? string.Empty, Text(r, "changed_by"), agent,
                agent == StatusSync.AgentName ? FromOf(feature, r["event_id"]!.GetValue<long>()) : null);
        }),
    ];

    private string? FromOf(string feature, long eventId) =>
        store.History(new HistoryFilter { Feature = feature }).Rows
            .FirstOrDefault(r => r["event_id"]!.GetValue<long>() == eventId)?["detail"]?["from"]?.GetValue<string>();

    public IReadOnlyList<StoreEvent> WatneyMessages() =>
    [
        .. store.History(new HistoryFilter { Agent = WatneyAgent }).Rows
            .Where(r => Text(r, "actor") == "watney" && Text(r, "kind") == "narration")
            .TakeLast(MessageLimit)
            .Select(r => EventOf(r, live: false)),
    ];

    public IReadOnlyCollection<string> LiveWorktrees() =>
    [
        .. store.InWorktree(null).Rows.Select(r => Text(r, "worktree_path")).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase),
    ];

    /// <summary>
    /// The live <c>progress</c> reports: the store's on-feature answer (latest presence report per agent and feature,
    /// not <c>done</c>, younger than the expiry) joined with the history for the report's detail.
    /// </summary>
    public IReadOnlyList<StoreEvent> LiveProgress()
    {
        var live = store.OnFeature(null).Rows
            .Select(r => (Agent: Text(r, "agent"), Feature: Text(r, "feature"), At: Text(r, "last_report_at")))
            .Where(r => r.Feature is not null)
            .ToList();
        return
        [
            .. live.Select(l => l.Feature!).Distinct(StringComparer.Ordinal)
                .SelectMany(feature => store.History(new HistoryFilter { Feature = feature }).Rows)
                .Where(r => Text(r, "kind") == "progress" && live.Contains((Text(r, "agent"), Text(r, "feature"), Text(r, "recorded_at"))))
                .Select(r => EventOf(r, live: true)),
        ];
    }

    /// <summary>The latest state per subject and agent: 002's <c>v_subject_state</c> (template v2 shape 5, research R18).</summary>
    public IReadOnlyList<SubjectState> SubjectStates() =>
    [
        .. store.SubjectState().Rows.Select(r => new SubjectState(
            Text(r, "subject") ?? string.Empty,
            Text(r, "subject_agent"),
            Text(r, "state") ?? string.Empty)),
    ];

    private static StoreEvent EventOf(JsonObject row, bool live) => new(
        Text(row, "agent") ?? string.Empty,
        Text(row, "actor") ?? string.Empty,
        Text(row, "kind") ?? string.Empty,
        Text(row, "feature"),
        Text(row, "place_type"),
        Text(row, "message"),
        Text(row, "recorded_at") ?? string.Empty,
        Text(row, "worktree_path"),
        live,
        row["detail"] as JsonObject is { } detail ? (JsonObject)detail.DeepClone() : null);

    private static string? Text(JsonObject row, string key) => row[key]?.GetValue<string>();
}
