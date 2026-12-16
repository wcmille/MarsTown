namespace MarsTown.Desk;

/// <summary>What a beacon kind reads from: the repository it describes. The desk keeps no state of its own (FR-010).</summary>
/// <param name="RepositoryRoot">Absolute path of the repository root.</param>
public sealed record DeskContext(string RepositoryRoot);
