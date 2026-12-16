using MarsTown.Store;

namespace MarsTown.Farm.Sols;

/// <summary>Finds the main checkout of a worktree through <see cref="RepositoryLocator"/> (FR-013).</summary>
public static class MainCheckout
{
    /// <summary>The main checkout's top folder: the parent of the git common directory. Outside a repository, the folder itself.</summary>
    public static string Root(string worktreeRoot)
    {
        try
        {
            var common = RepositoryLocator.Locate(worktreeRoot).CommonDir;
            return Path.GetFileName(common) == ".git" ? Path.GetDirectoryName(common)! : worktreeRoot;
        }
        catch (RepositoryNotFoundException)
        {
            return worktreeRoot;
        }
    }
}
