namespace MarsTown.Store;

/// <summary>
/// Where a report comes from: the repository's git common directory and the worktree (path and branch).
/// </summary>
/// <param name="CommonDir">Absolute path of the git common directory, shared by all worktrees.</param>
/// <param name="WorktreePath">Absolute, normalized path of the worktree's top folder.</param>
/// <param name="Branch">The checked-out branch, or <see cref="DetachedBranch"/>.</param>
public sealed record RepositoryInfo(string CommonDir, string WorktreePath, string Branch)
{
    public const string DetachedBranch = "(detached)";

    /// <summary>The one colony database of the repository (plan A9).</summary>
    public string DatabasePath => Path.Combine(CommonDir, "marstown", "colony.db");
}
