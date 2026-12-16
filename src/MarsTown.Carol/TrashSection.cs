using System.Text.Json.Nodes;
using MarsTown.Carol.Git;
using MarsTown.Store;

namespace MarsTown.Carol;

/// <summary>An item as the colony shows it: the git facts, 003's short reason, and the classification (data-model.md).</summary>
public sealed record ShownItem(TrashEntry Entry, string Reason, string Class, string ClassReason, bool Overridden, bool WillNotSweep)
{
    public const string NotYetListed = "not_yet_listed";

    public JsonObject ToJson() => new()
    {
        ["kind"] = Entry.Kind,
        ["name"] = Entry.Name,
        ["reason"] = Reason,
        ["branch"] = Entry.Branch,
        ["class"] = Class,
        ["class_reason"] = ClassReason,
        ["overridden"] = Overridden,
        ["will_not_sweep"] = WillNotSweep,
    };
}

/// <summary>The trash part of the colony (contracts/trash-colony-json.md): the items, the pile and the list state.</summary>
public sealed record TrashView(IReadOnlyList<ShownItem> Items, int Count, string ListState)
{
    public int PileSize => PileSizer.Size(Count);

    public JsonObject ToJson() => new()
    {
        ["trash"] = new JsonArray([.. Items.Select(i => (JsonNode)i.ToJson())]),
        ["trash_pile"] = new JsonObject
        {
            ["count"] = Count,
            ["pile_size"] = PileSize,
            ["cap"] = PileSizer.Cap,
            ["list_state"] = ListState,
        },
    };
}

/// <summary>Builds the trash section from git and the store; reads only (FR-001, FR-008).</summary>
public static class TrashSection
{
    public const string None = "none";
    public const string PathMissing = "path-missing";
    public const string Merged = "merged";
    public const string Unmerged = "unmerged";

    public static TrashView Build(string repoPath, ColonyStore store, IClock clock)
    {
        var entries = TrashDeriver.Derive(GitFacts.Read(repoPath));
        var list = CarolEvents.Lists(store).LastOrDefault();
        var items = entries.Select(e => Classify(e, list, ItemSafety.Of(e, inUseBy: null))).ToList();
        return new TrashView(items, items.Count, None);
    }

    /// <summary>The item with Carol's class lowered by the guard (research R5), or not yet listed.</summary>
    private static ShownItem Classify(TrashEntry entry, CarolList? list, Safety safety)
    {
        if (list?.Find(entry.Kind, entry.Name) is not { } listed)
        {
            return new ShownItem(entry, ReasonOf(entry), ShownItem.NotYetListed, safety.Reason, false, !safety.SafeToRemove);
        }

        var (cls, reason, overridden) = ItemSafety.Shown(listed.Class, listed.Reason, safety);
        return new ShownItem(entry, ReasonOf(entry), cls, reason, overridden, cls != ItemSafety.Remove);
    }

    /// <summary>003's short reason the item counts as trash: its folder is gone, or it is merged or not.</summary>
    private static string ReasonOf(TrashEntry entry) =>
        entry.Prunable ? PathMissing : entry.Merged ? Merged : Unmerged;
}
