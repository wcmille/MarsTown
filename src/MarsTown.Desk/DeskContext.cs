using MarsTown.Colony;
using MarsTown.Colony.Model;
using MarsTown.Colony.Sources;
using MarsTown.Store;

namespace MarsTown.Desk;

/// <summary>
/// What beacon kinds read: the project folder, its derived colony and its store (null when there is none). The desk
/// keeps no state of its own (FR-010): a context is built fresh from the files and the store each time.
/// </summary>
public sealed record DeskContext(string Folder, ColonyModel Colony, ColonyStore? Store)
{
    /// <summary>Reads <paramref name="folder"/> read-only (no status sync, nothing written) with its store.</summary>
    public static DeskContext Open(string folder, ColonyStore? store) =>
        new(folder, ColonyOpener.Open(folder, store is null ? null : new StoreReader(store)), store);

    /// <summary>Whether the store can be read; questions and merge items need it.</summary>
    public StoreState StoreState => Store is null ? StoreState.Missing : new StoreReader(Store).State;
}
