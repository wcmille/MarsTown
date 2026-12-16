using System.Text.Json.Nodes;
using MarsTown.Store;

namespace MarsTown.Workplaces;

/// <summary>
/// Reads the open suggestions and findings from the colony store (research R4, R12). An item is the agent and its
/// <c>detail.id</c>; it opens at its first <c>suggestion</c> or <c>finding</c> (whose title stays) and ends at a later
/// <c>resolved</c> whose agent and <c>detail.ref</c> match, written by any actor. A <c>resolved</c> that names no open
/// item is ignored, and an ended item does not open again. Rows of a newer template version are skipped by the store;
/// a store that cannot be read gives no items.
/// </summary>
public static class OpenItems
{
    public const string Suggestion = "suggestion";
    public const string Finding = "finding";
    public const string Resolved = "resolved";

    public static IReadOnlyList<OpenItem> Read(ColonyStore store)
    {
        ArgumentNullException.ThrowIfNull(store);
        List<JsonObject> rows;
        try
        {
            rows = [.. new[] { Suggestion, Finding, Resolved }
                .SelectMany(kind => store.History(new HistoryFilter { Kind = kind }).Rows)
                .OrderBy(r => r["event_id"]!.GetValue<long>())];
        }
        catch (StoreException)
        {
            return [];
        }

        return Derive(rows);
    }

    private static List<OpenItem> Derive(List<JsonObject> rows)
    {
        var open = new Dictionary<(string Agent, string Id), OpenItem>();
        var ended = new HashSet<(string Agent, string Id)>();
        foreach (var row in rows)
        {
            var agent = row["agent"]!.GetValue<string>();
            var detail = row["detail"] as JsonObject;
            if (row["kind"]!.GetValue<string>() == Resolved)
            {
                var reference = Key(agent, (string?)detail?["ref"]);
                if (open.Remove(reference))
                {
                    ended.Add(reference);
                }

                continue;
            }

            var key = Key(agent, (string?)detail?["id"]);
            if (!ended.Contains(key) && !open.ContainsKey(key))
            {
                open[key] = ItemOf(row, agent, detail!);
            }
        }

        return [.. open.Values.OrderBy(i => i.EventId)];
    }

    /// <summary>Agents match as the colony matches names, ignoring case; ids match exactly.</summary>
    private static (string Agent, string Id) Key(string agent, string? id) => (agent.ToUpperInvariant(), id ?? string.Empty);

    private static OpenItem ItemOf(JsonObject row, string agent, JsonObject detail) => new(
        agent,
        row["kind"]!.GetValue<string>(),
        (string)detail["id"]!,
        (string)detail["title"]!,
        detail["needs_decision"] is JsonValue needs && needs.GetValue<bool>(),
        row["recorded_at"]!.GetValue<string>(),
        row["event_id"]!.GetValue<long>(),
        (string?)row["feature"]);
}
