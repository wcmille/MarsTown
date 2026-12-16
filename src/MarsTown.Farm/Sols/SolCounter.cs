namespace MarsTown.Farm.Sols;

/// <summary>The sol counter, derived from the snapshot files, never kept as private state (FR-013, research R7).</summary>
public static class SolCounter
{
    /// <summary>The highest sol among the main checkout's snapshots; 0 when there are none.</summary>
    public static int Current(string worktreeRoot) => Highest(MainCheckout.Root(worktreeRoot));

    /// <summary>The number of the next day: one more than the highest in the main checkout's and this worktree's copies.</summary>
    public static int Next(string worktreeRoot) => Math.Max(Current(worktreeRoot), Highest(worktreeRoot)) + 1;

    private static int Highest(string root) => SnapshotStore.List(SnapshotStore.Folder(root)).DefaultIfEmpty(0).Max();
}
