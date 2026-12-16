using MarsTown.Aliens;
using MarsTown.Store;

namespace MarsTown.Farm.Adapters;

/// <summary>Feature 009's <c>AlienColony.TrackedTests</c> from the store's events, for the game's test-run record (T037).</summary>
public sealed class TrackedTestsAdapter(ColonyStore store) : ITrackedTests
{
    public ColonyStore Store { get; } = store;

    public IReadOnlySet<string> TrackedTests() => AlienProjector.Project(StoreEventReader.Read(Store)).TrackedTests;
}
