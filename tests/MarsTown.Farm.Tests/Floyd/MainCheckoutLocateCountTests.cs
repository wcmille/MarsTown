using MarsTown.Farm.Sols;
using MarsTown.Store;

namespace MarsTown.Farm.Tests.Floyd;

/// <summary>
/// The farm asks for the main checkout on every map refresh; finding it starts git, so a worktree's main checkout is
/// looked up once. A folder outside a repository is asked about again, since it may become one.
/// </summary>
public sealed class MainCheckoutLocateCountTests
{
    private static readonly string Main = Path.Combine(Path.GetTempPath(), "marstown-main");
    private static readonly string Worktree = Path.Combine(Main, ".claude", "worktrees", "a");

    private int located;

    [Fact]
    public void A_worktree_main_checkout_is_located_once_across_refreshes()
    {
        var finder = new MainCheckoutFinder(Locate);

        Assert.Equal(Main, finder.Root(Worktree));
        Assert.Equal(Main, finder.Root(Worktree));
        Assert.Equal(Main, finder.Root(Worktree));

        Assert.Equal(1, located);
    }

    [Fact]
    public void A_folder_outside_a_repository_is_asked_about_each_time()
    {
        var finder = new MainCheckoutFinder(_ => { located++; return null; });

        Assert.Equal(Worktree, finder.Root(Worktree));
        Assert.Equal(Worktree, finder.Root(Worktree));

        Assert.Equal(2, located);
    }

    private RepositoryInfo? Locate(string directory)
    {
        located++;
        return new RepositoryInfo(Path.Combine(Main, ".git"), directory, "a");
    }
}
