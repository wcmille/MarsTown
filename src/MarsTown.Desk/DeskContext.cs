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

    private StoreState? storeState;

    /// <summary>A copy made by <c>with</c> reads the state again: its store or <see cref="ReadState"/> may differ.</summary>
    private DeskContext(DeskContext original)
    {
        Folder = original.Folder;
        Colony = original.Colony;
        Store = original.Store;
        ReadState = original.ReadState;
    }

    /// <summary>How the store's state is read (a store query); tests count the reads.</summary>
    public Func<ColonyStore, StoreState> ReadState { get; init; } = static store => new StoreReader(store).State;

    /// <summary>Whether the store can be read; questions and merge items need it. Read once per context: every beacon kind and the notes ask.</summary>
    public StoreState StoreState => storeState ??= Store is null ? StoreState.Missing : ReadState(Store);
}
