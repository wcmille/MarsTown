using System.Globalization;
using System.Text.Json.Nodes;
using MarsTown.Colony.Sources;

namespace MarsTown.Colony.Tests.Harness;

/// <summary>In-memory stand-in for the 002 store, until its write path exists (research R11).</summary>
public sealed class FakeStore : IStoreReader
{
    private readonly List<JsonObject> reports = [];

    /// <summary>Missing until the first report, as the real store is created by its first write.</summary>
    public StoreState State { get; set; } = StoreState.Missing;

    public IReadOnlyList<JsonObject> Reports => reports;

    /// <summary>Records one report as given, stamped with <paramref name="recordedAt"/>.</summary>
    public void Report(JsonObject report, DateTimeOffset recordedAt)
    {
        var stored = (JsonObject)report.DeepClone();
        stored["recorded_at"] = recordedAt.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
        reports.Add(stored);
        if (State == StoreState.Missing)
        {
            State = StoreState.Available;
        }
    }
}
