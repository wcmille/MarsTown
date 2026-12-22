using System.Text.Json.Nodes;

namespace MarsTown.Store;

/// <summary>The history rows of several filters read as one list, for readers that only show what the store holds.</summary>
public static class MergedHistory
{
    /// <summary>
    /// The rows of every filter in <paramref name="filters"/>, oldest event first; rows of a newer template version are
    /// skipped by the store. A store that cannot be read gives no rows.
    /// </summary>
    public static IReadOnlyList<JsonObject> Read(ColonyStore store, IEnumerable<HistoryFilter> filters)
    {
        ArgumentNullException.ThrowIfNull(store);
        try
        {
            return [.. filters.SelectMany(f => store.History(f).Rows).OrderBy(r => r["event_id"]!.GetValue<long>())];
        }
        catch (StoreException)
        {
            return [];
        }
    }
}
