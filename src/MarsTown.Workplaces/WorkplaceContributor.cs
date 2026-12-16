using System.Text.Json.Nodes;
using MarsTown.Colony.Contributors;
using MarsTown.Colony.Registry;
using MarsTown.Store;

namespace MarsTown.Workplaces;

/// <summary>
/// Adds <c>places[].findings</c> to the audit office through 003's contributor hook (contracts/workplace-data.md):
/// Scrooge's open findings, ordered by event id, with their whole titles. No key when none is open or the store
/// cannot be read. Reads only. The field shows only while the audit office is among the places (003 lists a place
/// when an agent is there).
/// </summary>
public sealed class WorkplaceContributor(ColonyStore store) : IColonyContributor
{
    public const string Field = "findings";

    public string Name => "workplaces";

    public ColonyStore Store { get; } = store;

    public void Contribute(ColonyContext context, ColonyExtensions extensions)
    {
        ArgumentNullException.ThrowIfNull(extensions);
        var findings = WorkplaceAgents.Findings(OpenItems.Read(Store));
        if (findings.Count == 0)
        {
            return;
        }

        extensions.SetPlaceField(PlaceTypes.AuditOffice, Field, new JsonArray([.. findings.Select(f => (JsonNode)new JsonObject
        {
            ["id"] = f.Id,
            ["title"] = f.Title,
            ["needs_decision"] = f.NeedsDecision,
        })]));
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
