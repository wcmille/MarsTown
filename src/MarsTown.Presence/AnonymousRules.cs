namespace MarsTown.Presence;

/// <summary>Where one report puts an anonymous agent: a place, and the file when the place is the farm.</summary>
internal sealed record AnonymousPlace(PlaceRef Place, string? File);

/// <summary>
/// The place and state rules of one anonymous agent (017 FR-002 to FR-005, FR-012, FR-015): created at the colony
/// center, walking to the place of its latest report that gives one, and walking back to the center to vanish when it
/// is done or goes quiet. It never sleeps and has no house. Same settings and clock as <see cref="PresenceRules"/>.
/// </summary>
internal sealed class AnonymousRules(PresenceSettings settings, IPlaceDirectory places, DateTimeOffset now)
{
    private const string Farm = "farm";
    private const string ConstructionSite = "construction-site";

    /// <summary>When each answered question was answered, by question id.</summary>
    public IReadOnlyDictionary<long, DateTimeOffset> Answers { get; init; } = new Dictionary<long, DateTimeOffset>();

    /// <summary>
    /// A file inside the repository gives the farm with that file; else a feature that has a building gives the
    /// building; else no place (FR-003, FR-010, FR-011). Nothing is opened or run.
    /// </summary>
    public AnonymousPlace? PlaceOf(StoredReport report)
    {
        if (RepoPath.Normalize(report.File) is { } file && places.Resolve(Farm, null) is { } farm)
        {
            return new AnonymousPlace(farm, file);
        }

        return report.Feature is not null && places.Resolve(ConstructionSite, report.Feature) is { IsGeneric: false } building
            ? new AnonymousPlace(building, null)
            : null;
    }

    /// <summary>The row of <paramref name="group"/> now; null once it has left (or before it ever had a live stint).</summary>
    public PresenceRow? Row(AnonymousGroup group)
    {
        var reports = group.Reports;
        var start = StintStart(reports);
        AnonymousPlace? current = null;
        Walk? lastWalk = null;
        var settled = reports[start].At;
        for (var i = start; i < reports.Count; i++)
        {
            if (reports[i].Kind == StoredReport.Done || PlaceOf(reports[i]) is not { } place || Same(place, current))
            {
                continue;
            }

            lastWalk = new Walk(Id(current), place.Place.Id, reports[i].At, Later(reports[i].At, settings.Walk), WalkReason.Arrival)
            {
                FromFile = current?.File,
                ToFile = place.File,
            };
            current = place;
            settled = lastWalk.EndsAt;
        }

        var latest = reports[^1];
        if (latest.Kind == StoredReport.Done)
        {
            return Leaving(group, latest, current, latest.At, WalkReason.Done);
        }

        if (now - latest.At >= settings.Expiry)
        {
            return Leaving(group, latest, current, Later(latest.At, settings.Expiry), WalkReason.Expiry);
        }

        if (lastWalk is not null && now < lastWalk.EndsAt)
        {
            return Make(group, latest, AgentState.Walking, current, lastWalk, lastWalk.StartedAt, live: true);
        }

        var state = Waits(latest) ? AgentState.WaitingForDecision : AgentState.Working;
        var runStart = RunStart(reports, start);
        return Make(group, latest, state, current, null, runStart > settled ? runStart : settled, live: true);
    }

    /// <summary>The walk from the place back to the colony center; nothing when it is at the center or the walk is over.</summary>
    private PresenceRow? Leaving(AnonymousGroup group, StoredReport latest, AnonymousPlace? from, DateTimeOffset at, WalkReason reason)
    {
        var walkEnds = Later(at, settings.Walk);
        if (from is null || now >= walkEnds)
        {
            return null;
        }

        var walk = new Walk(from.Place.Id, PresenceRules.ColonyCenter, at, walkEnds, reason) { FromFile = from.File };
        return Make(group, latest, AgentState.Walking, null, walk, at, live: false) with { Place = null, File = null };
    }

    private static bool Same(AnonymousPlace place, AnonymousPlace? current) =>
        current is not null && current.Place.Id == place.Place.Id && string.Equals(current.File, place.File, StringComparison.OrdinalIgnoreCase);

    private static string Id(AnonymousPlace? place) => place?.Place.Id ?? PresenceRules.ColonyCenter;

    /// <summary>The first report of the current stint: reports within the expiry time of each other, no <c>done</c> between.</summary>
    private int StintStart(IReadOnlyList<StoredReport> reports)
    {
        var start = reports.Count - 1;
        while (start > 0 && reports[start - 1].Kind != StoredReport.Done && reports[start].At - reports[start - 1].At < settings.Expiry)
        {
            start--;
        }

        return start;
    }

    private bool Waits(StoredReport report) => report.IsDeveloperQuestion && !Answers.ContainsKey(report.Id);

    /// <summary>When the current state began within the stint, as for a named agent (005 FR-016).</summary>
    private DateTimeOffset RunStart(IReadOnlyList<StoredReport> reports, int stintStart)
    {
        var waiting = Waits(reports[^1]);
        var start = reports.Count - 1;
        while (start > stintStart && !Answers.ContainsKey(reports[start].Id) && Waits(reports[start - 1]) == waiting)
        {
            start--;
        }

        return Answers.TryGetValue(reports[start].Id, out var answeredAt) ? answeredAt : reports[start].At;
    }

    private static DateTimeOffset Later(DateTimeOffset at, TimeSpan span) =>
        span >= DateTimeOffset.MaxValue - at ? DateTimeOffset.MaxValue : at + span;

    private static PresenceRow Make(
        AnonymousGroup group, StoredReport latest, AgentState state, AnonymousPlace? place, Walk? walk, DateTimeOffset since, bool live) =>
        new(
            group.Name,
            latest.WorktreePath,
            latest.Branch,
            state,
            place?.Place.Id ?? PresenceRules.ColonyCenter,
            AtHouse: false,
            InsideBuilding: place is { Place.IsBuilding: true } && state is AgentState.Working or AgentState.WaitingForDecision,
            walk,
            since,
            live,
            null,
            group.Display)
        {
            Anonymous = true,
            File = place?.File,
            InstanceId = group.InstanceId,
        };
}
