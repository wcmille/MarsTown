using MarsTown.Store;
using Microsoft.Data.Sqlite;

namespace MarsTown.Presence;

/// <summary>
/// Derives presence from the store's reports, the agent definitions, the place registry and the clock (plan
/// summary, research R1). It reads only and keeps no state (FR-012).
/// </summary>
public sealed class PresenceCalculator(ColonyStore store, IAgentDirectory agents, IPlaceDirectory places, IClock clock)
{
    /// <summary>The warning for a reporting name with no definition file, followed by the name.</summary>
    public const string AgentUnknown = "agent-unknown: ";

    /// <summary>The warning when the database is missing or unreadable (spec Edge Cases).</summary>
    public const string PresenceDataMissing = "presence data missing";

    /// <summary>The names the game uses for itself and the developer: never agents, never warned about (002 template-v2.md 5).</summary>
    public static readonly IReadOnlySet<string> ReservedNames =
        new HashSet<string>(["Commander", "Watney", "StatusSync", "MarsTown"], StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// One row per agent per worktree where it is awake, ordered by agent then worktree path, plus a sleeping row for
    /// each worktree that went home within the sleeper window while another is awake (FR-020). An agent awake nowhere
    /// has one sleeping row at its house, with no worktree.
    /// </summary>
    public PresenceSnapshot Snapshot()
    {
        var now = clock.UtcNow;
        if (!File.Exists(store.Repository.DatabasePath))
        {
            return Missing(now);
        }

        PresenceRules rules;
        TimeSpan sleepWindow;
        ILookup<string?, StoredReport> reports;
        try
        {
            var settings = PresenceSettings.Read(store);
            sleepWindow = settings.Sleep;
            var readFrom = PresenceRules.ReadStart(settings, now);
            rules = new PresenceRules(settings, places, now) { Answers = StoredReport.Answers(store, readFrom) };
            reports = StoredReport.ReadAll(store, new HistoryFilter { Since = readFrom })
                .ToLookup(r => agents.Find(r.Agent)?.Name);
        }
        catch (SqliteException)
        {
            return Missing(now);
        }

        var rows = new List<PresenceRow>();
        foreach (var agent in agents.All())
        {
            var agentRows = reports[agent.Name]
                .GroupBy(r => r.WorktreePath, StringComparer.OrdinalIgnoreCase)
                .Select(byWorktree => rules.Row(agent, [.. byWorktree]))
                .ToList();
            if (agentRows.Any(r => r.State != AgentState.Sleeping))
            {
                rows.AddRange(agentRows.Where(r => r.State != AgentState.Sleeping || WentHomeWithin(r, now, sleepWindow)));
            }
            else
            {
                rows.Add(PresenceRules.IsCenterOnly(agent) ? rules.AtCenter(agent, []) : Asleep(agent, agentRows.Max(r => r.Since)));
            }
        }

        return new PresenceSnapshot(now, Labeled(rows), UnknownAgents(reports[null]));
    }

    /// <summary>
    /// A sleeping row whose walk home ended less than <paramref name="window"/> before <paramref name="now"/>: kept
    /// beside an awake sibling so the figure that walked home does not vanish (FR-020, decision D2).
    /// </summary>
    private static bool WentHomeWithin(PresenceRow row, DateTimeOffset now, TimeSpan window) =>
        row.Since is { } since && now - since < window;

    /// <summary>One warning per reporting name that has no definition file and is not reserved (US5.2).</summary>
    private static List<string> UnknownAgents(IEnumerable<StoredReport> unplaced) =>
    [
        .. unplaced
            .Select(r => r.Agent)
            .Where(name => !ReservedNames.Contains(name))
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .Select(name => AgentUnknown + name),
    ];

    /// <summary>No database, or one that cannot be read: everyone asleep, Picard at the center, and a warning.</summary>
    private PresenceSnapshot Missing(DateTimeOffset now)
    {
        var rules = new PresenceRules(new PresenceSettings(PresenceSettings.DefaultExpiry, PresenceSettings.DefaultWalk), places, now);
        var rows = agents.All().Select(agent => PresenceRules.IsCenterOnly(agent) ? rules.AtCenter(agent, []) : Asleep(agent, null));
        return new PresenceSnapshot(now, Labeled([.. rows]), [PresenceDataMissing]);
    }

    /// <summary>Who is on the feature or in the worktree <paramref name="value"/>, from live reports only (FR-008).</summary>
    /// <remarks>
    /// Who is on it is 002's <c>on-feature</c> or <c>in-worktree</c> answer; this adds <c>since</c>: the latest
    /// <c>started</c> report since the last <c>done</c>, otherwise the first report since then (research P3), read
    /// from the same window as the snapshot.
    /// </remarks>
    public PresenceAnswer Ask(OnWhat what, string value)
    {
        var who = what == OnWhat.Feature ? store.OnFeature(value) : store.InWorktree(value);
        var readFrom = PresenceRules.ReadStart(PresenceSettings.Read(store), clock.UtcNow);
        var rows = who.Rows.Select(row =>
        {
            var agent = (string)row["agent"]!;
            var worktree = (string)row["worktree_path"]!;
            var filter = new HistoryFilter
            {
                Agent = agent,
                Worktree = worktree,
                Feature = what == OnWhat.Feature ? value : null,
                Since = readFrom,
            };
            var lastReportAt = StoredReport.ParseTime((string)row["last_report_at"]!);
            return new PresenceAnswerRow(agent, worktree, (string)row["branch"]!, Since(StoredReport.ReadAll(store, filter)) ?? lastReportAt, lastReportAt);
        });
        return new PresenceAnswer(who.Answer ?? PresenceAnswer.Nobody, [.. rows]);
    }

    /// <summary>The latest <c>started</c> since the last <c>done</c>, else the first report since then.</summary>
    private static DateTimeOffset? Since(IReadOnlyList<StoredReport> reports)
    {
        var lastDone = reports.Select((r, i) => r.Kind == StoredReport.Done ? i : -1).DefaultIfEmpty(-1).Max();
        var stint = reports.Skip(lastDone + 1).ToList();
        return (stint.LastOrDefault(r => r.Kind == "started") ?? stint.FirstOrDefault())?.At;
    }

    /// <summary>Asleep in the house (FR-004).</summary>
    private static PresenceRow Asleep(AgentDefinition agent, DateTimeOffset? since) =>
        new(agent.Name, null, null, AgentState.Sleeping, null, AtHouse: true, InsideBuilding: false, null, since, Live: false, null, agent.Name);

    /// <summary>Ordered rows; an agent with several rows is labeled with each row's branch (data-model.md <c>label</c>).</summary>
    private static List<PresenceRow> Labeled(List<PresenceRow> rows) =>
    [
        .. rows
            .OrderBy(r => r.Agent, StringComparer.Ordinal)
            .ThenBy(r => r.WorktreePath, StringComparer.Ordinal)
            .Select(r => rows.Count(o => o.Agent == r.Agent) > 1 ? r with { Label = $"{r.Agent} ({r.Branch})" } : r),
    ];
}
