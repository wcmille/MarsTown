using System.Globalization;
using System.Text.Json.Nodes;
using MarsTown.Store;

namespace MarsTown.Aliens;

/// <summary>
/// Closes as lost the open aliens of Floyd's reports that have no test by Start new day (US3 sc.6, A7, the spec's
/// wording of research R6): in the store's worktree, each open alien with no test that was reported before the game's
/// latest test run and before the call. 008's <c>NewDay</c> calls it after recording that run and has already checked
/// the permission. It appends one <c>alien_closed</c> event per alien, as the commander and agent <c>MarsTown</c>.
/// </summary>
public sealed class LostAlienCloser(ColonyStore store, IClock clock)
{
    public const string GameAgent = "MarsTown";

    public ColonyStore Store { get; } = store;

    public IClock Clock { get; } = clock;

    /// <summary>The ids closed; none when nothing is lost.</summary>
    /// <exception cref="InvalidOperationException">The store rejected a close.</exception>
    public IReadOnlyList<string> Close()
    {
        var rows = StoreEventReader.Read(Store);
        var key = new WorktreeKey(Store.Repository.WorktreePath, Store.Repository.Branch);
        var run = rows.LastOrDefault(r => r.Kind == "test_result" && IsGame(r) && !IsUnreadable(r) && new WorktreeKey(r.WorktreePath, r.Branch) == key);
        if (run is null)
        {
            return [];
        }

        var now = Clock.UtcNow;
        var lost = AlienProjector.Project(rows).Aliens
            .Where(a => a.Worktree == key && a.Source == AlienSource.FloydReport && a.State == AlienState.Open && a.Test is null)
            .Where(a => a.History[0].EventId < run.Id && DateTimeOffset.Parse(a.History[0].RecordedAt, CultureInfo.InvariantCulture) <= now)
            .Select(a => a.Id)
            .ToList();
        foreach (var id in lost)
        {
            Write(id);
        }

        return lost;
    }

    private static bool IsGame(EventRow row) =>
        row.Detail?["source"] is JsonValue source && source.TryGetValue(out string? text) && text == "game";

    private static bool IsUnreadable(EventRow row) =>
        row.Detail?["outcome"] is JsonValue outcome && outcome.TryGetValue(out string? text) && text == "unreadable";

    private void Write(string alien)
    {
        var report = new JsonObject
        {
            ["template_version"] = 2,
            ["actor"] = "commander",
            ["agent"] = GameAgent,
            ["kind"] = "alien_closed",
            ["place_type"] = Colony.Registry.PlaceTypes.AlienAttackSite,
            ["message"] = $"Alien {alien} closed as lost: no test named it by Start new day.",
            ["detail"] = new JsonObject { ["alien"] = alien, ["reason"] = "lost" },
        };
        if (Store.Report(report.ToJsonString()) is ReportRejected rejected)
        {
            throw new InvalidOperationException("the store rejected an alien close: " + string.Join("; ", rejected.Reasons.Select(r => r.Message)));
        }
    }
}
