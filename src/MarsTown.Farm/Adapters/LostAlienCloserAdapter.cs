using MarsTown.Aliens;
using MarsTown.Store;

namespace MarsTown.Farm.Adapters;

/// <summary>Feature 009's <c>LostAlienCloser</c> behind 008's port; it holds the store (T037, 009 research R7).</summary>
public sealed class LostAlienCloserAdapter(ColonyStore store, IClock clock) : ILostAlienCloser
{
    public ColonyStore Store { get; } = store;

    public IClock Clock { get; } = clock;

    public void Close() => new LostAlienCloser(Store, Clock).Close();
}
