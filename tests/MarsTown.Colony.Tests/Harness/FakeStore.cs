using System.Globalization;
using System.Text.Json.Nodes;
using MarsTown.Colony.Sources;
using MarsTown.Store;

namespace MarsTown.Colony.Tests.Harness;

/// <summary>
/// In-memory stand-in for the 002 store, until its write path exists (research R11). Liveness follows 002 A2:
/// an agent's latest report is live when it is not <c>done</c> and younger than the expiry (30 minutes; age 30 is
/// expired), by the given clock.
/// </summary>
public sealed class FakeStore(IClock clock) : IStoreReader
{
    public static readonly TimeSpan Expiry = TimeSpan.FromMinutes(30);
    private readonly List<(JsonObject Report, DateTimeOffset At)> reports = [];

    /// <summary>Missing until the first report, as the real store is created by its first write.</summary>
    public StoreState State { get; set; } = StoreState.Missing;

    public IReadOnlyList<JsonObject> Reports => [.. reports.Select(r => r.Report)];

    /// <summary>Records one report as given, stamped with <paramref name="recordedAt"/>.</summary>
    public void Report(JsonObject report, DateTimeOffset recordedAt)
    {
        var stored = (JsonObject)report.DeepClone();
        stored["recorded_at"] = recordedAt.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
        reports.Add((stored, recordedAt));
        if (State == StoreState.Missing)
        {
            State = StoreState.Available;
        }
    }

    public IReadOnlyCollection<string> LiveWorktrees() =>
    [
        .. reports
            .GroupBy(r => r.Report["agent"]?.GetValue<string>()?.ToLowerInvariant())
            .Select(g => g.Last())
            .Where(r => r.Report["kind"]?.GetValue<string>() != "done" && clock.UtcNow - r.At < Expiry)
            .Select(r => r.Report["worktree"]?.GetValue<string>())
            .OfType<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase),
    ];
}
