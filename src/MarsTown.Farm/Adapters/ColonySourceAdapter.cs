using MarsTown.Colony;
using MarsTown.Colony.Contributors;
using MarsTown.Colony.Sources;

namespace MarsTown.Farm.Adapters;

/// <summary>Feature 3's colony as JSON for the snapshot: opened read-only (the game syncs status when it opens), with the given contributors.</summary>
public sealed class ColonySourceAdapter(IStoreReader? store, IReadOnlyList<IColonyContributor>? contributors = null) : IColonySource
{
    public IStoreReader? Store { get; } = store;

    public IReadOnlyList<IColonyContributor>? Contributors { get; } = contributors;

    public string DeriveColonyJson(string repoRoot) => ColonyJson.Write(ColonyOpener.Open(repoRoot, Store, Contributors));
}
