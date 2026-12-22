using System.Collections.Concurrent;
using MarsTown.Store;

namespace MarsTown.Farm.Sols;

/// <summary>Finds the main checkout of a worktree through <see cref="RepositoryLocator"/> (FR-013).</summary>
public static class MainCheckout
{
    private static readonly MainCheckoutFinder Shared = new(RepositoryLocator.TryLocate);

    /// <summary>The main checkout's top folder: the parent of the git common directory. Outside a repository, the folder itself.</summary>
    public static string Root(string worktreeRoot) => Shared.Root(worktreeRoot);
}

/// <summary>
/// Finds the main checkout of a worktree through <paramref name="locate"/>, which starts git, so a folder found in a
/// repository is located once: its main checkout does not move. A folder outside one is asked about again each time.
/// </summary>
public sealed class MainCheckoutFinder(Func<string, RepositoryInfo?> locate)
{
    private readonly ConcurrentDictionary<string, string> found = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The main checkout's top folder: the parent of the git common directory. Outside a repository, the folder itself.</summary>
    public string Root(string worktreeRoot)
    {
        if (found.TryGetValue(worktreeRoot, out var known))
        {
            return known;
        }

        if (locate(worktreeRoot) is not { } info)
        {
            return worktreeRoot;
        }

        var root = Path.GetFileName(info.CommonDir) == ".git" ? Path.GetDirectoryName(info.CommonDir)! : worktreeRoot;
        found.TryAdd(worktreeRoot, root);
        return root;
    }
}
