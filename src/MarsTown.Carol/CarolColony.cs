using System.Globalization;
using MarsTown.Colony.Contributors;
using MarsTown.Desk;
using MarsTown.Desk.Beacons;
using MarsTown.Store;

namespace MarsTown.Carol;

/// <summary>
/// Adds this feature's keys to each of 003's <c>trash</c> items and the top-level <c>trash_pile</c> through 003's
/// contributor hook (contracts/trash-colony-json.md). Reads only.
/// </summary>
public sealed class CarolContributor(string folder, ColonyStore store, IClock clock) : IColonyContributor
{
    public string Name => "carol";

    public void Contribute(ColonyContext context, ColonyExtensions extensions)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(extensions);
        var view = TrashSection.Build(folder, store, clock);
        foreach (var item in view.Items.Where(i => context.Colony.Trash.Any(t => t.Kind == i.Entry.Kind && t.Name == i.Entry.Name)))
        {
            var json = item.ToJson();
            foreach (var key in new[] { "branch", "class", "class_reason", "overridden", "will_not_sweep" })
            {
                extensions.SetTrashField(item.Entry.Kind, item.Entry.Name, key, json[key]?.DeepClone());
            }
        }

        extensions.SetTopLevel("trash_pile", view.PileJson());
    }
}

/// <summary>
/// 006's beacon kind for Carol's list: one item per item to remove, and this feature's fields (state, remove_count,
/// waiting_for, approvable, rest_rule_overrides) after them. No items when no beacon shows (data-model.md).
/// </summary>
public sealed class CarolBeaconKind(IClock clock) : IBeaconKind
{
    public string Name => CarolBeacon.Kind;

    public string Label => CarolBeacon.Label;

    public IReadOnlyList<BeaconItem> List(DeskContext context) =>
        Beacon(context) is { List: { } list } beacon
            ? [.. beacon.Items.Select(i => new BeaconItem(
                $"{list.Id.ToString(CultureInfo.InvariantCulture)}:{i.Kind}:{i.Name}",
                i.Name,
                CarolEvents.Carol,
                ColonyStore.FormatTime(list.MadeAt),
                false,
                i.Text))]
            : [];

    public IReadOnlyList<KeyValuePair<string, System.Text.Json.Nodes.JsonNode?>> Fields(DeskContext context) =>
        Beacon(context)?.Fields() ?? [];

    private CarolBeacon? Beacon(DeskContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.Store is null ? null : TrashSection.Build(context.Folder, context.Store, clock).Beacon;
    }
}
