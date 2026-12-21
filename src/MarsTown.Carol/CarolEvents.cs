using System.Globalization;
using System.Text.Json.Nodes;
using MarsTown.Colony.Registry;
using MarsTown.Store;

namespace MarsTown.Carol;

/// <summary>One item of Carol's list: its kind and name, her class (remove, keep or ask) and her reason.</summary>
public sealed record ListedEntry(string Kind, string Name, string Class, string Reason);

/// <summary>Carol's list (contracts/carol-events.md event 1); its id is the event id.</summary>
public sealed record CarolList(long Id, DateTimeOffset MadeAt, string Fingerprint, IReadOnlyList<ListedEntry> Items)
{
    public ListedEntry? Find(string kind, string name) => Items.FirstOrDefault(i => i.Kind == kind && i.Name == name);
}

/// <summary>Names of Carol's events in the colony store, and the reading of them (contracts/carol-events.md).</summary>
public static class CarolEvents
{
    /// <summary>Carol's workplace: <c>carol: trash-area</c> in <c>docs/Agent_Workplaces.md</c>, 003's registry name (FR-003).</summary>
    public const string PlaceType = PlaceTypes.TrashArea;

    public const string Carol = "Carol";
    public const string Commander = "Commander";
    public const string ListType = "carol_list";
    public const string ApprovalType = "carol_approval";
    public const string SweepType = "carol_sweep";

    /// <summary>Carol's lists, oldest first. Event text is data only; a class she did not define reads as ask.</summary>
    public static IReadOnlyList<CarolList> Lists(ColonyStore store) =>
        [.. Rows(store, CarolEvents.Carol, "decision", ListType).Select(ToList)];

    /// <summary>Carol's lists, the developer's approvals and Carol's sweeps, oldest first.</summary>
    public static CarolHistory History(ColonyStore store)
    {
        var approvals = Rows(store, Commander, "decision", ApprovalType)
            .Where(r => Text(r["actor"]) == "commander")
            .Select(r => new CarolApproval(Id(r), Long(r["detail"]!["list_id"]), Names(r["detail"]!["overrides_rest_rule"])))
            .ToList();
        var sweeps = Rows(store, Carol, "started", SweepType).Select(r => Sweep(r, done: false))
            .Concat(Rows(store, Carol, "done", SweepType).Select(r => Sweep(r, done: true)))
            .OrderBy(s => s.EventId)
            .ToList();
        return new CarolHistory(Lists(store), approvals, sweeps);
    }

    /// <summary>Events of <paramref name="agent"/> and <paramref name="kind"/> whose <c>detail.type</c> is <paramref name="type"/>, oldest first.</summary>
    internal static IEnumerable<JsonObject> Rows(ColonyStore store, string agent, string kind, string type) =>
        store.History(new HistoryFilter { Agent = agent, Kind = kind }).Rows
            .Where(r => r["detail"] is JsonObject d && d["type"] is JsonValue t && t.TryGetValue<string>(out var s) && s == type);

    internal static DateTimeOffset RecordedAt(JsonObject row) =>
        DateTimeOffset.Parse(row["recorded_at"]!.GetValue<string>(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    /// <summary>Names as a JSON array of strings, in order: the form of the name lists in Carol's events and beacon.</summary>
    internal static JsonArray NamesJson(IEnumerable<string> names) => new([.. names.Select(n => (JsonNode)JsonValue.Create(n))]);

    internal static string Text(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<string>(out var text) ? text : string.Empty;

    private static CarolList ToList(JsonObject row)
    {
        var detail = row["detail"]!.AsObject();
        var items = (detail["items"] as JsonArray ?? [])
            .OfType<JsonObject>()
            .Select(i => new ListedEntry(Text(i["kind"]), Text(i["name"]), KnownClass(Text(i["class"])), Text(i["reason"])))
            .ToList();
        return new CarolList(row["event_id"]!.GetValue<long>(), RecordedAt(row), Text(detail["fingerprint"]), items);
    }

    private static CarolSweep Sweep(JsonObject row, bool done)
    {
        var detail = row["detail"]!;
        var failed = (detail["failed"] as JsonArray ?? [])
            .OfType<JsonObject>()
            .Select(f => new SweepFailure(Text(f["name"]), Text(f["reason"])))
            .ToList();
        return new CarolSweep(Id(row), Long(detail["list_id"]), done, Names(detail["removed"]), failed);
    }

    private static long Id(JsonObject row) => row["event_id"]!.GetValue<long>();

    private static long Long(JsonNode? node) => node is JsonValue value && value.TryGetValue<long>(out var number) ? number : 0;

    private static List<string> Names(JsonNode? node) => [.. (node as JsonArray ?? []).Select(Text).Where(n => n.Length > 0)];

    private static string KnownClass(string cls) => cls is ItemSafety.Remove or ItemSafety.Keep ? cls : ItemSafety.Ask;
}
