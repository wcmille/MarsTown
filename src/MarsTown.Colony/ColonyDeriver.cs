using System.Globalization;
using MarsTown.Colony.Contributors;
using MarsTown.Colony.Model;
using MarsTown.Colony.Registry;
using MarsTown.Colony.Sources;

namespace MarsTown.Colony;

/// <summary>Turns the read sources into the colony. Pure: no input or output, no clock (SC-004).</summary>
public static class ColonyDeriver
{
    public static ColonyModel Derive(ColonySources sources)
    {
        var colony = new Builder();
        colony.AddPlace(PlaceTypes.ColonyCenter, PlaceTypes.ColonyCenter);
        colony.AddPlace(PlaceTypes.DataCore, PlaceTypes.DataCore);
        colony.Objects.Add(new(ObjectKinds.ColonyCenter, ObjectKinds.ColonyCenter, PlaceTypes.ColonyCenter, "Colony Center"));
        colony.Objects.Add(new(ObjectKinds.DataCore, ObjectKinds.DataCore, PlaceTypes.DataCore, "Data Core"));

        AddFeatures(colony, sources.Specs, sources.Store);
        AddReviewFlags(colony, sources.Store);
        colony.Messages.AddRange(sources.Store.Messages.Select(m => new WatneyMessage("Watney", m.Message ?? string.Empty, m.RecordedAt)));
        AddAgents(colony, sources.Agents, sources.Store.LatestPerAgent, DestroyedHouses(sources.Store));
        AddFacility(colony, sources.Store);
        AddTrash(colony, sources);
        colony.Warnings.AddRange(SourceWarnings(sources));
        return colony.Build();
    }

    /// <summary>
    /// Runs the contributors in registration order on the derived colony (research R17). A contributor that throws
    /// adds warning <c>contributor-failed</c> and nothing else.
    /// </summary>
    public static ColonyModel Contribute(ColonyModel colony, IStoreReader? store, IReadOnlyList<IColonyContributor> contributors)
    {
        var extensions = colony.Extensions;
        var addedObjects = new List<MapObject>();
        var failures = new List<Warning>();
        foreach (var contributor in contributors)
        {
            try
            {
                var own = new ColonyExtensions();
                contributor.Contribute(new ColonyContext(colony, store), own);
                extensions = extensions.Then(own);
                addedObjects.AddRange(own.Objects);
            }
            catch (Exception e)
            {
                failures.Add(new Warning("contributor-failed", contributor.Name, e.Message));
            }
        }

        return (colony with
        {
            Objects = [.. colony.Objects, .. addedObjects],
            Warnings = [.. colony.Warnings, .. failures],
            Extensions = extensions,
        }).Ordered();
    }

    private static void AddTrash(Builder colony, ColonySources sources)
    {
        colony.Trash.AddRange(TrashRules.Derive(sources.Git));
        if (colony.Trash.Count == 0)
        {
            return;
        }

        colony.AddPlace(PlaceTypes.TrashArea, PlaceTypes.TrashArea);
        foreach (var item in colony.Trash)
        {
            colony.Objects.Add(new MapObject($"{ObjectKinds.TrashItem}:{item.Kind}:{item.Name}", ObjectKinds.TrashItem, PlaceTypes.TrashArea, item.Name));
        }
    }

    private static void AddFeatures(Builder colony, IReadOnlyList<SpecFolder> specs, StoreSnapshot store)
    {
        var specIds = specs.Select(s => s.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var spec in specs)
        {
            var feature = DeriveFeature(spec, colony.Warnings);
            feature = feature with
            {
                StatusSynced = StatusSynced(feature, store, colony.Warnings),
                TasksTentativeDone = TentativeDone(feature, store.LiveProgress, specIds),
            };
            colony.Features.Add(feature);
            var site = $"{PlaceTypes.ConstructionSite}:{feature.Id}";
            colony.AddPlace(site, PlaceTypes.ConstructionSite);
            colony.Objects.Add(new MapObject($"{ObjectKinds.Building}:{feature.Id}", ObjectKinds.Building, site, BuildingLabel(feature)));
        }

        foreach (var shared in colony.Features.Where(f => f.Number is not null).GroupBy(f => f.Number).Where(g => g.Count() > 1))
        {
            var ids = string.Join(", ", shared.Select(f => f.Id).Order(StringComparer.Ordinal));
            colony.Warnings.Add(new Warning(
                "spec-number-duplicate",
                shared.Key!.Value.ToString("000", CultureInfo.InvariantCulture),
                $"feature number {shared.Key} is used by {ids}"));
        }
    }

    /// <summary>
    /// Whether the store's copy of the status equals the file's (research R10): null without a store; false, with a
    /// warning, when there is no copy or it differs.
    /// </summary>
    private static bool? StatusSynced(Feature feature, StoreSnapshot store, List<Warning> warnings)
    {
        if (store.State != StoreState.Available)
        {
            return null;
        }

        var copy = store.SpecStatuses.FirstOrDefault(c => c.Feature == feature.Id);
        if (copy?.Status == feature.Status)
        {
            return true;
        }

        warnings.Add(new Warning("status-out-of-step", feature.Id, copy is null
            ? $"the store has no copy; the spec file says {feature.Status}"
            : $"the store's copy is {copy.Status}; the spec file says {feature.Status}"));
        return false;
    }

    /// <summary>
    /// The latest live progress report's <c>detail.tasks_done</c> for the feature (T055), capped at its total, when it
    /// is ahead of the merged markdown; otherwise null. A value that is not a whole number of 0 or more is ignored.
    /// </summary>
    private static int? TentativeDone(Feature feature, IReadOnlyList<StoreEvent> liveProgress, HashSet<string> specIds)
    {
        var total = feature.TasksDone + feature.TasksRemaining;
        if (total == 0)
        {
            return null;
        }

        var reported = liveProgress
            .Where(e => e.Feature is not null && (e.Feature == feature.Id || (!specIds.Contains(e.Feature) && SpecReader.Names(feature.Id, e.Feature))))
            .OrderBy(e => e.RecordedAt, StringComparer.Ordinal)
            .Select(e => WholeNumber(e.Detail?["tasks_done"]))
            .LastOrDefault(n => n is not null);
        return reported is { } count && count > feature.TasksDone ? Math.Min(count, total) : null;
    }

    private static int? WholeNumber(System.Text.Json.Nodes.JsonNode? node) =>
        node is System.Text.Json.Nodes.JsonValue value && value.GetValueKind() == System.Text.Json.JsonValueKind.Number
            && value.TryGetValue<int>(out var number) && number >= 0 ? number : null;

    /// <summary>A flag stays while the latest copy is a flagged change by the status sync; a commander's change clears it.</summary>
    private static void AddReviewFlags(Builder colony, StoreSnapshot store) =>
        colony.ReviewFlags.AddRange(store.SpecStatuses
            .Where(c => c.From is not null && c.Agent == StatusSync.AgentName)
            .Select(c => new ReviewFlag(c.Feature, c.From!, c.Status, c.ChangedBy ?? "unknown")));

    private static Feature DeriveFeature(SpecFolder spec, List<Warning> warnings)
    {
        var number = SpecReader.NumberOf(spec.Id);
        if (number is null)
        {
            warnings.Add(new Warning("spec-number-missing", spec.Id, "the spec folder name has no number prefix; ordered by name after the numbered specs"));
        }

        var status = SpecReader.ParseStatus(spec.SpecText);
        if (spec.SpecText is null)
        {
            warnings.Add(new Warning("spec-file-missing", spec.Id, "no spec.md in the spec folder; shown as Draft"));
        }
        else if (status.WarningCode == SpecReader.StatusMissing)
        {
            warnings.Add(new Warning(SpecReader.StatusMissing, spec.Id, "no **Status**: line in spec.md; shown as Draft"));
        }
        else if (status.WarningCode == SpecReader.StatusUnrecognized)
        {
            warnings.Add(new Warning(SpecReader.StatusUnrecognized, spec.Id, $"status '{status.Text}' is not Draft, Planned, In progress, Built, Implemented or Done; shown as Draft"));
        }

        var tasks = SpecReader.CountTasks(spec.TasksText);
        return new Feature(
            spec.Id,
            number,
            SpecReader.NameOf(spec),
            status.Status,
            status.Text,
            null,
            SpecReader.StageOf(spec),
            tasks.Done,
            tasks.Remaining,
            tasks.Total == 0,
            tasks.Total == 0 ? 0 : (double)tasks.Done / tasks.Total);
    }

    /// <summary>The agents whose house's latest state is destroyed (research R18).</summary>
    private static HashSet<string> DestroyedHouses(StoreSnapshot store) =>
        store.SubjectStates
            .Where(s => s.Subject == "house" && s.State == SubjectState.Destroyed && s.Agent is not null)
            .Select(s => s.Agent!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>The facility place, listed with <c>locked</c> once the facility has a state (research R18).</summary>
    private static void AddFacility(Builder colony, StoreSnapshot store)
    {
        if (store.SubjectStates.LastOrDefault(s => s.Subject == "facility") is not { } facility)
        {
            return;
        }

        colony.Places.RemoveAll(p => p.Id == PlaceTypes.ResearchFacility);
        colony.Places.Add(new Place(PlaceTypes.ResearchFacility, PlaceTypes.ResearchFacility, facility.State == SubjectState.Destroyed));
    }

    private static void AddAgents(Builder colony, IReadOnlyList<AgentDefinition> definitions, IReadOnlyList<StoreEvent> latest, HashSet<string> destroyed)
    {
        var resolver = new PlaceResolver(colony.Features, colony.Warnings);
        var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var definition in definitions)
        {
            var name = AgentNameOf(colony, definition);
            known.Add(name);
            var key = name.ToLowerInvariant();
            var house = $"{PlaceTypes.House}:{key}";
            var types = definition.WorkplaceTypes ?? [];
            foreach (var unknown in types.Where(t => !PlaceTypes.IsKnown(t)))
            {
                colony.Warnings.Add(new Warning("workplace-unknown-type", definition.RelativePath, $"workplace type '{unknown}' is not in the place registry"));
            }

            // The store keeps one latest event per exact name; under several cases of the name the newest one wins.
            var report = latest.Where(e => string.Equals(e.Agent, name, StringComparison.OrdinalIgnoreCase)).MaxBy(e => e.RecordedAt, StringComparer.Ordinal);
            var place = resolver.Resolve(name, house, [.. types.Where(PlaceTypes.IsKnown)], report);
            if (destroyed.Contains(name))
            {
                // The house is demolished: the agent stays listed, with no house and, when idle, no place.
                var away = place == house ? null : place;
                colony.Agents.Add(new AgentInfo(name, true, null, types, away, LastReportOf(report)));
                AddAgentObject(colony, key, name, away);
                continue;
            }

            colony.Agents.Add(new AgentInfo(name, true, house, types, place, LastReportOf(report)));
            colony.AddPlace(house, PlaceTypes.House);
            colony.Objects.Add(new MapObject(house, ObjectKinds.House, house, name));
            AddAgentObject(colony, key, name, place);
        }

        foreach (var report in latest.Where(e => !known.Contains(e.Agent) && !ReservedNames.IsReserved(e.Agent)))
        {
            colony.Agents.Add(new AgentInfo(report.Agent, false, null, [], null, LastReportOf(report)));
            colony.Warnings.Add(new Warning("agent-unknown", report.Agent, "reports from an agent with no definition file; no house and no place"));
        }
    }

    private static void AddAgentObject(Builder colony, string key, string name, string? place)
    {
        if (place is null)
        {
            return;
        }

        colony.AddPlace(place, place.Split(':')[0]);
        colony.Objects.Add(new MapObject($"{ObjectKinds.Agent}:{key}", ObjectKinds.Agent, place, name));
    }

    private static string AgentNameOf(Builder colony, AgentDefinition definition)
    {
        if (definition.Name is null)
        {
            colony.Warnings.Add(new Warning("agent-name-missing", definition.RelativePath, "no name: in the front matter; named from the file name"));
        }

        if (definition.WorkplaceTypes is null)
        {
            colony.Warnings.Add(new Warning("agent-workplace-missing", definition.RelativePath, "no Workplace: line; the agent stays at its house"));
        }

        return definition.Name ?? AgentFileReader.Capitalize(Path.GetFileNameWithoutExtension(definition.RelativePath));
    }

    private static LastReport? LastReportOf(StoreEvent? report) =>
        report is null ? null : new LastReport(report.Kind, report.Feature, report.PlaceType, report.RecordedAt, report.Live);

    private static string BuildingLabel(Feature feature) =>
        feature.Number is { } number ? number.ToString("000", CultureInfo.InvariantCulture) : feature.Id;

    private static IEnumerable<Warning> SourceWarnings(ColonySources sources)
    {
        if (!sources.Git.IsRepository)
        {
            yield return new Warning("not-a-git-repository", "git", "not a git repository; worktrees, branches and the store are not read");
            yield break;
        }

        if (sources.Git.DefaultBranch is null)
        {
            yield return new Warning("default-branch-missing", "git", "no main or master branch; branches are not judged as trash");
        }

        switch (sources.Store.State)
        {
            case StoreState.Missing:
                yield return new Warning("store-missing", "store", "no colony store found; store-backed parts are empty");
                break;
            case StoreState.Unreadable:
                yield return new Warning("store-unreadable", "store", "the colony store is from a newer template version; store-backed parts are empty");
                break;
        }
    }

    /// <summary>The lists being filled during one derivation.</summary>
    private sealed class Builder
    {
        public List<Feature> Features { get; } = [];

        public List<AgentInfo> Agents { get; } = [];

        public List<Place> Places { get; } = [];

        public List<MapObject> Objects { get; } = [];

        public List<TrashItem> Trash { get; } = [];

        public List<Warning> Warnings { get; } = [];

        public List<ReviewFlag> ReviewFlags { get; } = [];

        public List<WatneyMessage> Messages { get; } = [];

        /// <summary>Adds a place once; a second add of the same id is ignored.</summary>
        public void AddPlace(string id, string type)
        {
            if (!Places.Any(p => p.Id == id))
            {
                Places.Add(new Place(id, type));
            }
        }

        public ColonyModel Build() => new ColonyModel(Features, Agents, Places, Objects, Trash, Messages, ReviewFlags, Warnings).Ordered();
    }
}
