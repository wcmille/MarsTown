using System.Globalization;
using System.Text.Json.Nodes;

namespace MarsTown.Aliens.Tests.Harness;

/// <summary>
/// Event rows built in memory, as the store would give them back: ids from 1, one second apart, worktree "W1" on
/// branch b1 or "W2" on branch b2. The projection is tested on these without a store.
/// </summary>
public sealed class EventScript
{
    public static readonly WorktreeKey W1 = new("C:/repo/W1", "b1");
    public static readonly WorktreeKey W2 = new("C:/repo/W2", "b2");

    private readonly List<EventRow> rows = [];

    public IReadOnlyList<EventRow> Rows => rows;

    public static string TimeOf(long id) =>
        new DateTimeOffset(2026, 12, 16, 10, 0, 0, TimeSpan.Zero).AddSeconds(id).ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);

    /// <summary>Adds <paramref name="report"/> as the next row and returns its id.</summary>
    public long Add(JsonObject report, WorktreeKey? worktree = null)
    {
        var key = worktree ?? W1;
        var id = rows.Count + 1L;
        rows.Add(new EventRow(
            id,
            TimeOf(id),
            key.WorktreePath,
            key.Branch,
            report["template_version"]!.GetValue<int>(),
            report["actor"]!.GetValue<string>(),
            report["agent"]!.GetValue<string>(),
            report["kind"]!.GetValue<string>(),
            null,
            null,
            report["detail"]?.DeepClone().AsObject()));
        return id;
    }

    public AlienColony Project() => AlienProjector.Project(rows);
}
