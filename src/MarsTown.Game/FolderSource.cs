using System.Text.Json.Nodes;
using MarsTown.Colony;
using MarsTown.Colony.Sources;
using MarsTown.Presence;
using MarsTown.Store;

namespace MarsTown.Game;

/// <summary>
/// Reads a project folder for the window: 003's colony with the folder's store, and presence added through its
/// contributor (feature 005). Without a git repository there is no store, so no presence. It only reads.
/// </summary>
public sealed class FolderSource
{
    private readonly string folder;
    private readonly ColonyStore? store;
    private readonly PresenceContributor? presence;

    public FolderSource(string folder, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        this.folder = folder;
        try
        {
            store = new ColonyStore(RepositoryLocator.Locate(folder), clock);
            presence = new PresenceContributor(store, clock);
        }
        catch (RepositoryNotFoundException)
        {
            store = null;
        }
    }

    /// <summary>True when the folder has a store, so <see cref="Presence"/> has snapshots.</summary>
    public bool HasPresence => presence is not null;

    public ColonySnapshot Colony()
    {
        try
        {
            var colony = store is null
                ? ColonyOpener.Open(folder, store: null)
                : ColonyOpener.Open(folder, new StoreReader(store), [presence!]);
            return new ColonySnapshot(ColonyJson.Write(colony), HistoryJson());
        }
        catch (NoSpecsException)
        {
            return new ColonySnapshot("", "");
        }
    }

    /// <summary>The store's event history as rows for the ticker; none when there is no readable store.</summary>
    private string HistoryJson()
    {
        if (store is null)
        {
            return "";
        }

        try
        {
            return new JsonArray([.. store.History(new HistoryFilter()).Rows.Select(r => r.DeepClone())]).ToJsonString();
        }
        catch (StoreException)
        {
            return "";
        }
    }

    /// <summary>The presence snapshot written into the latest colony read; an empty one before any.</summary>
    public PresenceSnapshot Presence() => presence?.LastSnapshot ?? new PresenceSnapshot(DateTimeOffset.MinValue, [], []);
}
