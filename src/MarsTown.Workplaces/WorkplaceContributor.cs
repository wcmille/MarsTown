using System.Text.Json.Nodes;
using MarsTown.Colony.Contributors;
using MarsTown.Colony.Model;
using MarsTown.Colony.Registry;
using MarsTown.Colony.Sources;
using MarsTown.Store;

namespace MarsTown.Workplaces;

/// <summary>
/// Adds <c>places[].findings</c> through 003's contributor hook (contracts/workplace-data.md, FR-013): each of
/// Scrooge's open findings is listed at the building of the feature its report names (found by folder name or
/// number, as 003 finds it), or at the audit office when it names none or one with no building; ordered by event
/// id, titles whole. No key on a place with none, or when the store cannot be read. Reads only. A place shows the
/// field only while it is among the places (003 lists the audit office only while an agent is there, D18).
/// </summary>
public sealed class WorkplaceContributor(ColonyStore store) : IColonyContributor
{
    public const string Field = "findings";

    public string Name => "workplaces";

    public ColonyStore Store { get; } = store;

    public void Contribute(ColonyContext context, ColonyExtensions extensions)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(extensions);
        foreach (var place in WorkplaceAgents.Findings(OpenItems.Read(Store)).GroupBy(f => PlaceOf(f.Feature, context.Colony)))
        {
            extensions.SetPlaceField(place.Key, Field, new JsonArray([.. place.Select(f => (JsonNode)new JsonObject
            {
                ["id"] = f.Id,
                ["title"] = f.Title,
                ["needs_decision"] = f.NeedsDecision,
            })]));
        }
    }

    /// <summary>The building of <paramref name="feature"/> when it has one in the colony, else the audit office.</summary>
    public static string PlaceOf(string? feature, ColonyModel colony)
    {
        ArgumentNullException.ThrowIfNull(colony);
        var found = feature is null
            ? null
            : colony.Features.FirstOrDefault(f => f.Id == feature) ?? colony.Features.FirstOrDefault(f => SpecReader.Names(f.Id, feature));
        var site = found is null ? null : $"{PlaceTypes.ConstructionSite}:{found.Id}";
        return site is not null && colony.Places.Any(p => p.Id == site) ? site : PlaceTypes.AuditOffice;
    }
}

/// <summary>Whose open items this feature shows: Xavier's suggestions and Scrooge's findings (spec US2).</summary>
public static class WorkplaceAgents
{
    public const string Xavier = "Xavier";
    public const string Scrooge = "Scrooge";

    public static IReadOnlyList<OpenItem> Suggestions(IReadOnlyList<OpenItem> items) => Of(items, Xavier, OpenItems.Suggestion);

    public static IReadOnlyList<OpenItem> Findings(IReadOnlyList<OpenItem> items) => Of(items, Scrooge, OpenItems.Finding);

    private static List<OpenItem> Of(IReadOnlyList<OpenItem> items, string agent, string kind) =>
        [.. items.Where(i => i.Kind == kind && string.Equals(i.Agent, agent, StringComparison.OrdinalIgnoreCase))];
}
