using MarsTown.Colony.Sources;
using MarsTown.Store;

namespace MarsTown.Colony;

/// <summary>
/// The game's status sync (FR-014 amended 2026-12-16): run once when the game opens a folder and again at Start new
/// day (008 T031). It writes the status copies through the store port only when the folder has <c>specs/</c>, is in
/// a git repository and its store is available. It never creates a store and never throws for a store, repository or
/// file failure: it returns null and the map keeps what it has (the stale marks show the difference).
/// </summary>
public static class GameStatusSync
{
    /// <summary>Syncs the folder's store; null when nothing was synced.</summary>
    public static SyncResult? Run(string folder, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(folder);
        if (!Directory.Exists(Path.Combine(folder, "specs")))
        {
            return null;
        }

        RepositoryInfo repository;
        try
        {
            repository = RepositoryLocator.Locate(folder);
        }
        catch (StoreException)
        {
            return null;
        }

        return Run(folder, repository, clock);
    }

    /// <summary>As above with the folder's repository already located (null: none), so the caller locates it once.</summary>
    public static SyncResult? Run(string folder, RepositoryInfo? repository, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(folder);
        if (repository is null || !Directory.Exists(Path.Combine(folder, "specs")))
        {
            return null;
        }

        ColonyStore store;
        try
        {
            store = new ColonyStore(repository, clock);
        }
        catch (StoreException)
        {
            return null;
        }

        return Run(folder, new StoreReader(store), new StoreWriter(store), clock);
    }

    /// <summary>As above over the given ports; null when the store is not available or the sync fails.</summary>
    public static SyncResult? Run(string folder, IStoreReader reader, IStoreWriter writer, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(reader);
        try
        {
            return reader.State == StoreState.Available ? new StatusSync(folder, reader, writer, clock).Run() : null;
        }
        catch (Exception e) when (e is StoreException or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
