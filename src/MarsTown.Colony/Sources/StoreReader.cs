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

    /// <summary>The reads of the last snapshot that do not depend on the clock, and the newest event they were read at.</summary>
    private sealed record Timeless(
        NewestEvent Newest,
        QueryResult AgentsNow,
        IReadOnlyList<SpecStatusCopy> SpecStatuses,
        IReadOnlyList<StoreEvent> Messages,
        IReadOnlyList<SubjectState> SubjectStates);

    private Timeless? kept;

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

    public IReadOnlyList<StoreEvent> LatestPerAgent() =>
        store.ReadTogether(reads => LatestPerAgent(reads.AgentsNow().Rows, reads.InWorktree(null).Rows));

    /// <summary>
    /// The store read once for the model: each view once (perf D2), on one connection (perf D13); anything but an
    /// available store gives an empty snapshot.
    /// </summary>
    public StoreSnapshot Snapshot()
    {
        if (!File.Exists(store.Repository.DatabasePath))
        {
            return StoreSnapshot.Empty(StoreState.Missing);
        }

        var stateRead = false;
        try
        {
            return store.ReadTogether(reads =>
            {
                var timeless = TimelessReads(reads);
                stateRead = true;
                if (timeless.AgentsNow.Skipped.Count != 0)
                {
                    return StoreSnapshot.Empty(StoreState.Unreadable);
                }

                var inWorktree = reads.InWorktree(null).Rows;
                return new StoreSnapshot(StoreState.Available, LatestPerAgent(timeless.AgentsNow.Rows, inWorktree), timeless.SpecStatuses,
                    timeless.Messages, LiveWorktrees(inWorktree), timeless.SubjectStates, LiveProgress(reads));
            });
        }
        catch (StoreException) when (!stateRead)
        {
            // As State: a store that cannot be opened or read reads as unreadable.
            return StoreSnapshot.Empty(StoreState.Unreadable);
        }
    }

    /// <summary>
    /// The reads that do not depend on the clock: those of the last snapshot while the store's newest event is the same
    /// (perf D1), else read now and kept. The live views are always read, since the clock alone can change them.
    /// </summary>
    private Timeless TimelessReads(StoreReads reads)
    {
        var newest = reads.NewestEvent();
        if (newest is not null && kept is { } last && last.Newest == newest)
        {
            return last;
        }

        var agents = reads.AgentsNow();
        if (newest is null || agents.Skipped.Count != 0)
        {
            return new Timeless(new NewestEvent(0, string.Empty), agents, [], [], []);
        }

        var timeless = new Timeless(newest, agents, SpecStatuses(reads), WatneyMessages(reads), SubjectStates(reads));
        kept = timeless;
        return timeless;
    }

    private static IReadOnlyList<StoreEvent> LatestPerAgent(IReadOnlyList<JsonObject> agentsNow, IReadOnlyList<JsonObject> inWorktree)
    {
        var live = inWorktree.Select(r => r["event_id"]!.GetValue<long>()).ToHashSet();
        return
        [
            .. agentsNow.Select(r => EventOf(r, Text(r, "kind") != "done"
                && live.Contains(r["event_id"]!.GetValue<long>()))),
        ];
    }

    /// <summary>
    /// The <c>v_spec_status</c> rows; for a copy written by the status sync, its <c>detail.from</c> from the history, read
    /// in one query for all of them.
    /// </summary>
    public IReadOnlyList<SpecStatusCopy> SpecStatuses() => store.ReadTogether(SpecStatuses);

    private static IReadOnlyList<SpecStatusCopy> SpecStatuses(StoreReads reads)
    {
        var rows = reads.SpecStatus(null).Rows;
        var synced = rows.Where(r => Text(r, "agent") == StatusSync.AgentName).Select(r => r["event_id"]!.GetValue<long>()).ToList();
        var from = synced.Count == 0
            ? []
            : reads.History(new HistoryFilter { EventIds = synced }).Rows
                .ToDictionary(r => r["event_id"]!.GetValue<long>(), r => r["detail"]?["from"]?.GetValue<string>());
        return
        [
            .. rows.Select(r =>
            {
                var feature = Text(r, "feature") ?? string.Empty;
                var agent = Text(r, "agent") ?? string.Empty;
                return new SpecStatusCopy(feature, Text(r, "status") ?? string.Empty, Text(r, "changed_by"), agent,
                    agent == StatusSync.AgentName ? from.GetValueOrDefault(r["event_id"]!.GetValue<long>()) : null);
            }),
        ];
    }

    public IReadOnlyList<StoreEvent> WatneyMessages() => store.ReadTogether(WatneyMessages);

    private static IReadOnlyList<StoreEvent> WatneyMessages(StoreReads reads) =>
    [
        .. reads.History(new HistoryFilter { Agent = WatneyAgent, Actor = "watney", Kind = "narration", Limit = MessageLimit }).Rows
            .Select(r => EventOf(r, live: false)),
    ];

    public IReadOnlyCollection<string> LiveWorktrees() => store.ReadTogether(reads => LiveWorktrees(reads.InWorktree(null).Rows));

    private static IReadOnlyCollection<string> LiveWorktrees(IReadOnlyList<JsonObject> inWorktree) =>
    [
        .. inWorktree.Select(r => Text(r, "worktree_path")).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase),
    ];

    /// <summary>
    /// The live <c>progress</c> reports: the store's on-feature answer (latest presence report per agent and feature,
    /// not <c>done</c>, younger than the expiry) joined with the history for the report's detail.
    /// </summary>
    public IReadOnlyList<StoreEvent> LiveProgress() => store.ReadTogether(LiveProgress);

    private static IReadOnlyList<StoreEvent> LiveProgress(StoreReads reads)
    {
        var onFeature = reads.OnFeature(null).Rows
            .Where(r => Text(r, "feature") is not null)
            .ToList();
        var liveIds = onFeature.Select(r => r["event_id"]!.GetValue<long>()).ToHashSet();
        if (liveIds.Count == 0)
        {
            return [];
        }

        // One query for all features, in the order the features were first listed, oldest first within each.
        var order = onFeature.Select(r => Text(r, "feature")!).Distinct(StringComparer.Ordinal)
            .Select((feature, i) => (feature, i)).ToDictionary(f => f.feature, f => f.i, StringComparer.Ordinal);
        return
        [
            .. reads.History(new HistoryFilter { Kind = "progress", EventIds = liveIds }).Rows
                .Where(r => Text(r, "feature") is { } feature && order.ContainsKey(feature))
                .OrderBy(r => order[Text(r, "feature")!])
                .Select(r => EventOf(r, live: true)),
        ];
    }

    /// <summary>The latest state per subject and agent: 002's <c>v_subject_state</c> (template v2 shape 5, research R18).</summary>
    public IReadOnlyList<SubjectState> SubjectStates() => store.ReadTogether(SubjectStates);

    private static IReadOnlyList<SubjectState> SubjectStates(StoreReads reads) =>
    [
        .. reads.SubjectState().Rows.Select(r => new SubjectState(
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
