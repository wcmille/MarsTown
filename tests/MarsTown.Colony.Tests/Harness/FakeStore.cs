using System.Globalization;
using System.Text.Json.Nodes;
using MarsTown.Colony.Sources;
using MarsTown.Store;

namespace MarsTown.Colony.Tests.Harness;

/// <summary>
/// In-memory stand-in for the 002 store (research R11). Liveness follows 002 A2: an agent's latest report is live
/// when it is not <c>done</c> and younger than the expiry (30 minutes; age 30 is expired), by the given clock.
/// A report's <c>worktree</c> key (a harness-only field) is the worktree it was made in.
/// </summary>
public sealed class FakeStore(IClock clock) : IStoreReader, IStoreWriter
{
    public static readonly TimeSpan Expiry = TimeSpan.FromMinutes(30);
    public const int MessageLimit = 50;
    private readonly List<(JsonObject Report, DateTimeOffset At)> reports = [];

    /// <summary>Missing until the first report, as the real store is created by its first write.</summary>
    public StoreState State { get; set; } = StoreState.Missing;

    public IReadOnlyList<JsonObject> Reports => [.. reports.Select(r => r.Report)];

    /// <summary>Records one report as given, stamped with <paramref name="recordedAt"/>.</summary>
    public void Report(JsonObject report, DateTimeOffset recordedAt)
    {
        var stored = (JsonObject)report.DeepClone();
        stored["recorded_at"] = Format(recordedAt);
        reports.Add((stored, recordedAt));
        if (State == StoreState.Missing)
        {
            State = StoreState.Available;
        }
    }

    /// <summary>The model's writes, stamped with the clock.</summary>
    public string? Report(JsonObject report)
    {
        Report(report, clock.UtcNow);
        return null;
    }

    public IReadOnlyList<StoreEvent> LatestPerAgent() =>
    [
        .. reports
            .GroupBy(r => Text(r.Report, "agent"), StringComparer.Ordinal)
            .Select(g => g.Last())
            .Select(r => EventOf(r.Report, r.At, IsLive(r.Report, r.At))),
    ];

    public IReadOnlyList<SpecStatusCopy> SpecStatuses() =>
    [
        .. reports
            .Where(r => Text(r.Report, "kind") == "spec_status" && Text(r.Report, "feature") is not null)
            .GroupBy(r => Text(r.Report, "feature")!, StringComparer.Ordinal)
            .Select(g => g.Last().Report)
            .Select(r => new SpecStatusCopy(
                Text(r, "feature")!,
                r["detail"]?["status"]?.GetValue<string>() ?? string.Empty,
                r["detail"]?["changed_by"]?.GetValue<string>(),
                Text(r, "agent") ?? string.Empty,
                r["detail"]?["from"]?.GetValue<string>())),
    ];

    public IReadOnlyList<StoreEvent> WatneyMessages() =>
    [
        .. reports
            .Where(r => Text(r.Report, "actor") == "watney" && Text(r.Report, "kind") == "narration")
            .TakeLast(MessageLimit)
            .Select(r => EventOf(r.Report, r.At, false)),
    ];

    public IReadOnlyCollection<string> LiveWorktrees() =>
    [
        .. LatestPerAgent().Where(e => e.Live).Select(e => e.WorktreePath).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase),
    ];

    public IReadOnlyList<StoreEvent> LiveProgress() =>
    [
        .. reports
            .Where(r => Text(r.Report, "feature") is not null)
            .GroupBy(r => (Agent: Text(r.Report, "agent")?.ToLowerInvariant(), Feature: Text(r.Report, "feature")))
            .Select(g => g.Last())
            .Where(r => Text(r.Report, "kind") == "progress" && IsLive(r.Report, r.At))
            .Select(r => EventOf(r.Report, r.At, true)),
    ];

    public IReadOnlyList<SubjectState> SubjectStates() =>
    [
        .. reports
            .Select(r => r.Report)
            .Where(r => Text(r, "kind") == "decision" && r["detail"]?["state"] is not null && r["detail"]?["subject"] is not null)
            .Select(r => new SubjectState(
                r["detail"]!["subject"]!.GetValue<string>(),
                r["detail"]!["agent"]?.GetValue<string>(),
                r["detail"]!["state"]!.GetValue<string>()))
            .GroupBy(s => (s.Subject, Agent: s.Agent?.ToLowerInvariant()))
            .Select(g => g.Last()),
    ];

    private bool IsLive(JsonObject report, DateTimeOffset at) => Text(report, "kind") != "done" && clock.UtcNow - at < Expiry;

    private static StoreEvent EventOf(JsonObject r, DateTimeOffset at, bool live) => new(
        Text(r, "agent") ?? string.Empty,
        Text(r, "actor") ?? "agent",
        Text(r, "kind") ?? string.Empty,
        Text(r, "feature"),
        Text(r, "place_type"),
        Text(r, "message"),
        Format(at),
        Text(r, "worktree"),
        live,
        r["detail"]?.DeepClone().AsObject());

    private static string? Text(JsonObject report, string key) => report[key]?.GetValue<string>();

    private static string Format(DateTimeOffset at) =>
        at.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
}
