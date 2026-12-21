using System.Globalization;
using System.Text.Json.Nodes;
using MarsTown.Colony.Sources;
using MarsTown.Store;

namespace MarsTown.Desk.Beacons;

/// <summary>What the store's beacon kinds share: a query's rows when the store can be read, and an event's id as an item's ref.</summary>
internal static class StoreRows
{
    /// <summary>The rows of <paramref name="query"/>; none when the store is missing or cannot be read.</summary>
    public static IReadOnlyList<JsonObject> Of(DeskContext context, Func<ColonyStore, QueryResult> query)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.StoreState == StoreState.Available ? query(context.Store!).Rows : [];
    }

    /// <summary>The row's event id, as an action names it.</summary>
    public static string Ref(JsonObject row) => row["event_id"]!.GetValue<long>().ToString(CultureInfo.InvariantCulture);
}
