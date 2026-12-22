namespace MarsTown.Presence;

/// <summary>Where a report puts an agent: a place, or its house with a note (contracts/workplace-line.md).</summary>
internal sealed record Placement(PlaceRef? Place, string? Note);

/// <summary>The state and place rules of one agent in one worktree (research R2, data-model.md).</summary>
internal sealed class PresenceRules(PresenceSettings settings, IPlaceDirectory places, DateTimeOffset now)
{
    /// <summary>When each answered question was answered, by question id; an answered question no longer waits (FR-016).</summary>
    public IReadOnlyDictionary<long, DateTimeOffset> Answers { get; init; } = new Dictionary<long, DateTimeOffset>();

    public const string NoWorkplaceLine = "no Workplace line";
    public const string NoPlaceTypeNamed = "several workplace types; the report names none";
    public const string NotInWorkplaceList = "type not in this agent's Workplace list";
    public const string NotOnMapYet = "workplace type not on the map yet: ";
    public const string NoSpecFor = "no spec for ";
    public const string NoBuildingFor = "no building for ";
    public const string ColonyCenter = "colony-center";

    /// <summary>The row of <paramref name="agent"/> from its reports in one worktree, oldest first.</summary>
    public PresenceRow Row(AgentDefinition agent, IReadOnlyList<StoredReport> reports)
    {
        if (IsPicard(agent))
        {
            return AtCenter(agent, reports);
        }

        var latest = reports[^1];
        return latest.Kind == StoredReport.Done ? Finished(agent, reports) : Present(agent, reports);
    }

    public const string Picard = "Picard";

    /// <summary>Picard, by name without regard to case (FR-006, research R5). Another agent whose workplace is the colony center is a normal agent.</summary>
    public static bool IsPicard(AgentDefinition agent) => string.Equals(agent.Name, Picard, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Always at the colony center: never walks, sleeps or expires, and reports naming other places do not move
    /// it (FR-006). A live report sets the state; with none (<paramref name="reports"/> may be empty) it is working.
    /// </summary>
    public PresenceRow AtCenter(AgentDefinition agent, IReadOnlyList<StoredReport> reports)
    {
        var place = places.Resolve(ColonyCenter, null);
        var note = place is null ? NotOnMapYet + ColonyCenter : null;
        var row = new PresenceRow(
            agent.Name, null, null, AgentState.Working, place?.Id, AtHouse: place is null, InsideBuilding: false, null, null, Live: false, note, agent.Name);
        if (reports.Count == 0)
        {
            return row;
        }

        var latest = reports[^1];
        row = row with { WorktreePath = latest.WorktreePath, Branch = latest.Branch };
        if (latest.Kind == StoredReport.Done || now - latest.At >= settings.Expiry)
        {
            return row;
        }

        var state = Waits(latest) ? AgentState.WaitingForDecision : AgentState.Working;
        return row with { State = state, Since = RunStart(reports, StintStart(reports)), Live = true };
    }

    /// <summary>Where <paramref name="report"/> puts <paramref name="agent"/>; notes are fixed text, never report text.</summary>
    public Placement Place(AgentDefinition agent, StoredReport report)
    {
        if (agent.WorkplaceTypes.Count == 0)
        {
            return new Placement(null, NoWorkplaceLine);
        }

        string type;
        if (report.PlaceType is null)
        {
            if (agent.WorkplaceTypes.Count > 1)
            {
                return new Placement(null, NoPlaceTypeNamed);
            }

            type = agent.WorkplaceTypes[0];
        }
        else
        {
            type = WorkplaceLine.Normalize(report.PlaceType);
            if (!agent.WorkplaceTypes.Contains(type, StringComparer.Ordinal))
            {
                return new Placement(null, NotInWorkplaceList);
            }
        }

        return places.Resolve(type, report.Feature) switch
        {
            null => new Placement(null, NotOnMapYet + type),
            { IsGeneric: true } generic => new Placement(generic, (generic.Type == "construction-site" ? NoSpecFor : NoBuildingFor) + report.Feature),
            var place => new Placement(place, null),
        };
    }

    /// <summary>After <c>done</c>: the walk home from where the agent was, then sleep (US1.2, A2).</summary>
    private PresenceRow Finished(AgentDefinition agent, IReadOnlyList<StoredReport> reports)
    {
        var done = reports[^1];
        var from = Place(agent, done).Place ?? PreviousPlace(agent, reports);
        var walkEnds = Later(done.At, settings.Walk);
        if (from is not null && now < walkEnds)
        {
            var walk = new Walk(from.Id, agent.House, done.At, walkEnds, WalkReason.Done);
            return Make(agent, done, AgentState.Walking, null, walk, done.At, live: false, note: null);
        }

        return Make(agent, done, AgentState.Sleeping, null, null, from is null ? done.At : walkEnds, live: false, note: null);
    }

    /// <summary>The place of the latest report before <c>done</c> that named one.</summary>
    private PlaceRef? PreviousPlace(AgentDefinition agent, IReadOnlyList<StoredReport> reports)
    {
        for (var i = reports.Count - 2; i >= 0 && Continues(reports[i], reports[i + 1]); i--)
        {
            if (Place(agent, reports[i]).Place is { } place)
            {
                return place;
            }
        }

        return null;
    }

    /// <summary>The latest report is not <c>done</c>: walking in from the house, working or waiting, then walking home at expiry.</summary>
    private PresenceRow Present(AgentDefinition agent, IReadOnlyList<StoredReport> reports)
    {
        var latest = reports[^1];
        var placement = Place(agent, latest);
        if (now - latest.At >= settings.Expiry)
        {
            return Expired(agent, latest, placement.Place);
        }

        var stint = StintStart(reports);
        var arrives = Later(stint.At, settings.Walk);
        var arrival = IsArrival(reports, stint) && placement.Place is not null;
        if (arrival && now < arrives)
        {
            var walk = new Walk(agent.House, placement.Place!.Id, stint.At, arrives, WalkReason.Arrival);
            return Make(agent, latest, AgentState.Walking, placement.Place, walk, stint.At, live: true, placement.Note) with { AtHouse = false };
        }

        var arrived = arrival ? arrives : stint.At;
        var runStart = RunStart(reports, stint);
        var state = Waits(latest) ? AgentState.WaitingForDecision : AgentState.Working;
        return Make(agent, latest, state, placement.Place, null, runStart > arrived ? runStart : arrived, live: true, placement.Note);
    }

    /// <summary>Silent for the expiry time: the walk home from the place, then sleep (FR-005).</summary>
    private PresenceRow Expired(AgentDefinition agent, StoredReport latest, PlaceRef? from)
    {
        var expiredAt = Later(latest.At, settings.Expiry);
        var walkEnds = Later(expiredAt, settings.Walk);
        if (from is not null && now < walkEnds)
        {
            var walk = new Walk(from.Id, agent.House, expiredAt, walkEnds, WalkReason.Expiry);
            return Make(agent, latest, AgentState.Walking, null, walk, expiredAt, live: false, note: null);
        }

        return Make(agent, latest, AgentState.Sleeping, null, null, from is null ? expiredAt : walkEnds, live: false, note: null);
    }

    /// <summary>
    /// The first report of the current stint: reports follow each other within the expiry time with no
    /// <c>done</c> between them.
    /// </summary>
    private StoredReport StintStart(IReadOnlyList<StoredReport> reports)
    {
        var start = reports.Count - 1;
        while (start > 0 && Continues(reports[start - 1], reports[start]))
        {
            start--;
        }

        return reports[start];
    }

    private bool Continues(StoredReport previous, StoredReport next) =>
        previous.Kind != StoredReport.Done && next.At - previous.At < settings.Expiry;

    /// <summary>
    /// The start of the reports read: twice the expiry plus the walk before now (research R3, widened by one expiry
    /// so that a stint start within expiry plus walk is known to be an arrival).
    /// </summary>
    public DateTimeOffset ReadFrom => ReadStart(settings, now);

    /// <inheritdoc cref="ReadFrom"/>
    public static DateTimeOffset ReadStart(PresenceSettings settings, DateTimeOffset now) =>
        Earlier(Earlier(Earlier(now, settings.Expiry), settings.Expiry), settings.Walk);

    /// <summary><paramref name="at"/> plus <paramref name="span"/>, or the latest time there is when that is past it (a huge expiry the store accepts).</summary>
    private static DateTimeOffset Later(DateTimeOffset at, TimeSpan span) =>
        span >= DateTimeOffset.MaxValue - at ? DateTimeOffset.MaxValue : at + span;

    /// <summary><paramref name="at"/> minus <paramref name="span"/>, or the earliest time there is when that is before it.</summary>
    private static DateTimeOffset Earlier(DateTimeOffset at, TimeSpan span) =>
        span >= at - DateTimeOffset.MinValue ? DateTimeOffset.MinValue : at - span;

    /// <summary>
    /// True when the stint started with the agent at its house. A stint that starts with the oldest report read
    /// more than expiry plus walk ago may continue an unread earlier report, so it is not known to be an arrival;
    /// it started long before any walk could still show, so this only keeps the walk out of <c>since</c>.
    /// </summary>
    private bool IsArrival(IReadOnlyList<StoredReport> reports, StoredReport stint) =>
        !ReferenceEquals(stint, reports[0]) || stint.At >= Later(ReadFrom, settings.Expiry);

    /// <summary>A developer question with no answer yet.</summary>
    private bool Waits(StoredReport report) => report.IsDeveloperQuestion && !Answers.ContainsKey(report.Id);

    /// <summary>
    /// When the current state began within the stint: the first of the latest reports that all give the same state
    /// (working, or waiting); an answered question starts working again at its answer's time.
    /// </summary>
    private DateTimeOffset RunStart(IReadOnlyList<StoredReport> reports, StoredReport stint)
    {
        var waiting = Waits(reports[^1]);
        var start = reports.Count - 1;
        while (!ReferenceEquals(reports[start], stint) && !Answers.ContainsKey(reports[start].Id) && Waits(reports[start - 1]) == waiting)
        {
            start--;
        }

        return Answers.TryGetValue(reports[start].Id, out var answeredAt) ? answeredAt : reports[start].At;
    }

    private static PresenceRow Make(
        AgentDefinition agent, StoredReport latest, AgentState state, PlaceRef? place, Walk? walk, DateTimeOffset since, bool live, string? note) =>
        new(
            agent.Name,
            latest.WorktreePath,
            latest.Branch,
            state,
            place?.Id,
            AtHouse: place is null,
            InsideBuilding: place is { IsBuilding: true } && state is AgentState.Working or AgentState.WaitingForDecision,
            walk,
            since,
            live,
            note,
            agent.Name);
}
