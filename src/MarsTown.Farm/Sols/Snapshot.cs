using MarsTown.Farm.Plots;

namespace MarsTown.Farm.Sols;

/// <summary>What a snapshot file holds (contracts/snapshot-v1.md): the colony JSON, the farm and the game's test run for a sol.</summary>
public sealed record Snapshot(int Sol, DateOnly Date, string ColonyJson, FarmView Farm, TestRunResult Tests);

/// <summary>A snapshot could not be written; the day does not advance.</summary>
public sealed class SnapshotWriteException(string message, Exception? inner = null) : Exception(message, inner);
