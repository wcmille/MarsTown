using System.Globalization;
using MarsTown.Colony.Model;
using MarsTown.Colony.Registry;
using MarsTown.Colony.Sources;

namespace MarsTown.Colony;

/// <summary>
/// Where an agent is (research R6). Its house unless its latest report is live. A live report that names a place
/// type must name one of the agent's workplace types; without one, a named feature leads to that feature's
/// construction site when the agent works on construction sites, and an agent with exactly one workplace type goes
/// to it. A construction site needs a feature with a spec. Anything else leaves the agent at its house.
/// </summary>
internal sealed class PlaceResolver(IReadOnlyList<Feature> features, List<Warning> warnings)
{
    /// <summary>The place id for <paramref name="agent"/>; <paramref name="usable"/> are its registry workplace types.</summary>
    public string Resolve(string agent, string house, IReadOnlyList<string> usable, StoreEvent? latest)
    {
        if (latest is not { Live: true })
        {
            return house;
        }

        if (latest.PlaceType is { } named)
        {
            var type = PlaceTypes.Normalize(named);
            if (usable.Contains(type, StringComparer.Ordinal))
            {
                return PlaceFor(agent, house, type, latest.Feature);
            }

            warnings.Add(new Warning("place-type-not-listed", agent, $"report names place type '{type}', which is not in the agent's Workplace: list; the agent stays at its house"));
            return house;
        }

        if (latest.Feature is not null && usable.Contains(PlaceTypes.ConstructionSite, StringComparer.Ordinal))
        {
            return PlaceFor(agent, house, PlaceTypes.ConstructionSite, latest.Feature);
        }

        return usable.Count == 1 ? PlaceFor(agent, house, usable[0], latest.Feature) : house;
    }

    private string PlaceFor(string agent, string house, string type, string? feature)
    {
        if (type == PlaceTypes.House)
        {
            return house;
        }

        if (type != PlaceTypes.ConstructionSite)
        {
            return type;
        }

        if (feature is null)
        {
            return house;
        }

        if (FindFeature(feature) is { } found)
        {
            return $"{PlaceTypes.ConstructionSite}:{found.Id}";
        }

        warnings.Add(new Warning("place-feature-missing", agent, $"report names feature '{feature}', which has no spec; the agent stays at its house"));
        return house;
    }

    /// <summary>A feature by its folder name, or by number (<c>002</c> or <c>2</c>).</summary>
    private Feature? FindFeature(string feature)
    {
        var exact = features.FirstOrDefault(f => f.Id == feature);
        if (exact is not null)
        {
            return exact;
        }

        var number = int.TryParse(feature, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : SpecReader.NumberOf(feature);
        return number is null ? null : features.FirstOrDefault(f => f.Number == number);
    }
}
