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
    /// <summary>Opens <paramref name="folder"/>; <paramref name="store"/> null means no store was found.</summary>
    public static ColonyModel Open(string folder, IStoreReader? store)
    {
        if (!Directory.Exists(Path.Combine(folder, "specs")))
        {
            throw new NoSpecsException(folder);
        }

        var state = store?.State ?? StoreState.Missing;
        var sources = new ColonySources(
            SpecReader.ReadAll(folder),
            AgentFileReader.ReadAll(folder),
            GitReader.Read(folder),
            state,
            state == StoreState.Available ? store!.LiveWorktrees() : []);
        return ColonyDeriver.Derive(sources);
    }
}
