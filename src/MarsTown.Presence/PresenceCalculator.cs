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

    /// <summary>The names the game uses for itself and the developer: never agents, never warned about (002 template-v2.md 5; 003's registry).</summary>
    public static readonly IReadOnlySet<string> ReservedNames =
        new HashSet<string>(Colony.Registry.ReservedNames.All, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// One row per agent per worktree where it is awake (working, walking or waiting), ordered by agent then worktree
    /// path; the worktrees that went home have no row while another is awake (FR-020, amended 2026-12-16). An agent
    /// awake nowhere has one sleeping row at its house, with no worktree. The anonymous agents (017) follow, in the
    /// farm's row order, while they are present.
    /// </summary>
    public PresenceSnapshot Snapshot()
    {
        var now = clock.UtcNow;
        if (!File.Exists(store.Repository.DatabasePath))
        {
            return Missing(now);
        }

        Window? window;
        try
        {
            window = store.ReadTogether(reads => ReadWindow(reads, now));
        }
        catch (Exception ex) when (ex is SqliteException or StoreException)
        {
            return Missing(now);
        }

        if (window is not (var settings, var answers, var stored))
        {
            return Missing(now);
        }

        var rules = new PresenceRules(settings, places, now) { Answers = answers };
        var anonymous = new AnonymousRules(settings, places, now) { Answers = answers };
        var names = new Dictionary<string, string?>(StringComparer.Ordinal);
        var reports = stored.ToLookup(r => DefinedName(r.Agent, names));

        var rows = new List<PresenceRow>();
        foreach (var agent in agents.All())
        {
            var agentRows = reports[agent.Name]
                .GroupBy(r => r.WorktreePath, StringComparer.OrdinalIgnoreCase)
                .Select(byWorktree => rules.Row(agent, [.. byWorktree]))
                .ToList();
            var isPicard = PresenceRules.IsPicard(agent);
            var awake = agentRows.Where(r => isPicard ? r.Live : r.State != AgentState.Sleeping).ToList();
            if (awake.Count > 0)
            {
                rows.AddRange(awake);
            }
            else
            {
                rows.Add(isPicard ? rules.AtCenter(agent, []) : Asleep(agent, agentRows.Max(r => r.Since)));
            }
        }

        var anonymousRows = AnonymousAgents.Groups(reports[null]).Select(anonymous.Row).OfType<PresenceRow>();
        return new PresenceSnapshot(now, [.. Labeled(rows), .. anonymousRows], UnknownAgents(reports[null]));
    }

    /// <summary>What a snapshot reads from the store.</summary>
    private sealed record Window(PresenceSettings Settings, IReadOnlyDictionary<long, DateTimeOffset> Answers, IReadOnlyList<StoredReport> Reports);

    /// <summary>
    /// The settings, then the answers and the reports of the window they give, all on one connection; null when the
    /// file has no schema yet.
    /// </summary>
    private static Window? ReadWindow(StoreReads reads, DateTimeOffset now)
    {
        if (!reads.HasDatabase)
        {
            return null;
        }

        var settings = PresenceSettings.Read(reads);
        var readFrom = PresenceRules.ReadStart(settings, now);
        return new Window(settings, StoredReport.Answers(reads, readFrom), StoredReport.ReadAll(reads, new HistoryFilter { Since = readFrom }));
    }

    /// <summary>The definition name of a reporting name, null for none; each spelling is looked up once in <paramref name="names"/>.</summary>
    private string? DefinedName(string reported, Dictionary<string, string?> names)
    {
        if (!names.TryGetValue(reported, out var name))
        {
            name = agents.Find(reported)?.Name;
            names[reported] = name;
        }

        return name;
    }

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
        var rows = agents.All().Select(agent => PresenceRules.IsPicard(agent) ? rules.AtCenter(agent, []) : Asleep(agent, null));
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
                Since = readFrom,
            };
            var lastReportAt = StoredReport.ParseTime((string)row["last_report_at"]!);
            var feature = what == OnWhat.Feature ? value : null;
            return new PresenceAnswerRow(agent, worktree, (string)row["branch"]!, Since(StoredReport.ReadAll(store, filter), feature) ?? lastReportAt, lastReportAt);
        });
        return new PresenceAnswer(who.Answer ?? PresenceAnswer.Nobody, [.. rows]);
    }

    /// <summary>The latest <c>started</c> since the last <c>done</c> in the worktree, else the first report since then, scoped to <paramref name="feature"/> when given.</summary>
    private static DateTimeOffset? Since(IReadOnlyList<StoredReport> reports, string? feature)
    {
        var lastDone = reports.Select((r, i) => r.Kind == StoredReport.Done ? i : -1).DefaultIfEmpty(-1).Max();
        var stint = reports.Skip(lastDone + 1).Where(r => feature is null || r.Feature == feature).ToList();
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
