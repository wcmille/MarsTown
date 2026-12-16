using System.Globalization;
using MarsTown.Colony.Model;
using MarsTown.Colony.Registry;
using MarsTown.Colony.Sources;

namespace MarsTown.Colony;

/// <summary>Turns the read sources into the colony. Pure: no input or output, no clock (SC-004).</summary>
public static class ColonyDeriver
{
    public static ColonyModel Derive(ColonySources sources)
    {
        var features = new List<Feature>();
        var agents = new List<AgentInfo>();
        var places = new List<Place> { new(PlaceTypes.ColonyCenter, PlaceTypes.ColonyCenter), new(PlaceTypes.DataCore, PlaceTypes.DataCore) };
        var objects = new List<MapObject>
        {
            new(ObjectKinds.ColonyCenter, ObjectKinds.ColonyCenter, PlaceTypes.ColonyCenter, "Colony Center"),
            new(ObjectKinds.DataCore, ObjectKinds.DataCore, PlaceTypes.DataCore, "Data Core"),
        };
        var warnings = new List<Warning>();

        foreach (var spec in sources.Specs)
        {
            var feature = DeriveFeature(spec);
            features.Add(feature);
            var site = $"{PlaceTypes.ConstructionSite}:{feature.Id}";
            places.Add(new Place(site, PlaceTypes.ConstructionSite));
            objects.Add(new MapObject($"{ObjectKinds.Building}:{feature.Id}", ObjectKinds.Building, site, BuildingLabel(feature)));
        }

        foreach (var definition in sources.Agents)
        {
            var name = definition.Name ?? Path.GetFileNameWithoutExtension(definition.RelativePath);
            var key = name.ToLowerInvariant();
            var house = $"{PlaceTypes.House}:{key}";
            agents.Add(new AgentInfo(name, true, house, definition.WorkplaceTypes ?? [], house, null));
            places.Add(new Place(house, PlaceTypes.House));
            objects.Add(new MapObject(house, ObjectKinds.House, house, name));
            objects.Add(new MapObject($"{ObjectKinds.Agent}:{key}", ObjectKinds.Agent, house, name));
        }

        warnings.AddRange(SourceWarnings(sources));
        return new ColonyModel(features, agents, places, objects, [], [], [], warnings).Ordered();
    }

    private static Feature DeriveFeature(SpecFolder spec)
    {
        var lines = (spec.SpecText ?? string.Empty).Split('\n').Select(l => l.TrimEnd('\r')).ToList();
        const string titlePrefix = "# Feature Specification:";
        const string statusPrefix = "**Status**:";
        var title = lines.FirstOrDefault(l => l.StartsWith(titlePrefix, StringComparison.Ordinal));
        var status = lines.FirstOrDefault(l => l.StartsWith(statusPrefix, StringComparison.Ordinal));
        var dash = spec.Id.IndexOf('-', StringComparison.Ordinal);
        int? number = dash > 0 && int.TryParse(spec.Id[..dash], NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : null;
        return new Feature(
            spec.Id,
            number,
            title is null ? spec.Id : title[titlePrefix.Length..].Trim(),
            FeatureStatus.Draft,
            status?[statusPrefix.Length..].Trim(),
            null,
            Stage.Blueprint,
            0,
            0,
            true,
            0);
    }

    private static string BuildingLabel(Feature feature) =>
        feature.Number is { } number ? number.ToString("000", CultureInfo.InvariantCulture) : feature.Id;

    private static IEnumerable<Warning> SourceWarnings(ColonySources sources)
    {
        if (!sources.Git.IsRepository)
        {
            yield return new Warning("not-a-git-repository", "git", "not a git repository; worktrees, branches and the store are not read");
            yield break;
        }

        switch (sources.Store)
        {
            case StoreState.Missing:
                yield return new Warning("store-missing", "store", "no colony store found; store-backed parts are empty");
                break;
            case StoreState.Unreadable:
                yield return new Warning("store-unreadable", "store", "the colony store is from a newer template version; store-backed parts are empty");
                break;
        }
    }
}
