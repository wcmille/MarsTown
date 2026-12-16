namespace MarsTown.Colony.Sources;

/// <summary>Whether the colony store can be read (FR-019, spec edge case "store missing, empty or newer").</summary>
public enum StoreState
{
    Missing,
    Available,
    Unreadable,
}

/// <summary>
/// The model's read port on the 002 store (research R11). The calls for reports, spec statuses and messages come
/// with 003 T019; the real adapter over the 002 library is 003 T022.
/// </summary>
public interface IStoreReader
{
    StoreState State { get; }
}
