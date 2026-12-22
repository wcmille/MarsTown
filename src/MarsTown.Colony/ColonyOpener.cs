using MarsTown.Colony.Model;
using MarsTown.Colony.Sources;

namespace MarsTown.Colony;

/// <summary>The folder has no <c>specs/</c> directory, so it is not a project the model can open (FR-015).</summary>
public sealed class NoSpecsException(string folder)
    : Exception($"no specs/ directory found in {folder}")
{
    public string Folder { get; } = folder;
}

/// <summary>Opens a project folder: checks it, reads its sources and derives the colony.</summary>
public static class ColonyOpener
{
    /// <summary>
    /// Opens <paramref name="folder"/> as the game does: runs the status sync first (US4 sc.6), then derives. Without a
    /// git repository there is no store, so nothing is synced.
    /// </summary>
    public static ColonyModel Open(string folder, IStoreReader store, IStoreWriter writer, Store.IClock clock)
    {
        var git = Directory.Exists(Path.Combine(folder, "specs")) ? GitReader.Read(folder) : null;
        if (git is { IsRepository: true } && store.State == StoreState.Available)
        {
            new StatusSync(folder, store, writer, clock).Run();
        }

        return Open(folder, store, null, git);
    }

    /// <summary>
    /// Opens <paramref name="folder"/> read-only; <paramref name="store"/> null means no store was found.
    /// <paramref name="contributors"/> add their parts after derivation, in order (research R17).
    /// </summary>
    public static ColonyModel Open(string folder, IStoreReader? store, IReadOnlyList<Contributors.IColonyContributor>? contributors = null) =>
        Open(folder, store, contributors, null);

    /// <summary>As the public overload, with the git state already read (null: read it here).</summary>
    private static ColonyModel Open(string folder, IStoreReader? store, IReadOnlyList<Contributors.IColonyContributor>? contributors, GitState? known)
    {
        if (!Directory.Exists(Path.Combine(folder, "specs")))
        {
            throw new NoSpecsException(folder);
        }

        var git = known ?? GitReader.Read(folder);
        var sources = new ColonySources(
            SpecReader.ReadAll(folder),
            AgentFileReader.ReadAll(folder),
            git,
            git.IsRepository ? StoreSnapshot.Read(store) : StoreSnapshot.Empty(StoreState.Missing));
        var colony = ColonyDeriver.Derive(sources);
        return contributors is { Count: > 0 } ? ColonyDeriver.Contribute(colony, store, contributors) : colony;
    }
}
