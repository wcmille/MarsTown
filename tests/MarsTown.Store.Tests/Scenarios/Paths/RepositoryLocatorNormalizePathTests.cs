namespace MarsTown.Store.Tests.Scenarios.Paths;

/// <summary>
/// How the store writes a path it is given: trimmed, full, with the platform's separators, and no trailing separator
/// except at a root.
/// </summary>
public sealed class RepositoryLocatorNormalizePathTests
{
    private static readonly string Dir = Path.Combine(Path.GetTempPath(), "marstown-paths", "a");

    [Fact]
    public void A_trailing_separator_is_removed()
    {
        Assert.Equal(Dir, RepositoryLocator.NormalizePath(Dir + Path.DirectorySeparatorChar));
        Assert.Equal(Dir, RepositoryLocator.NormalizePath(Dir + Path.AltDirectorySeparatorChar));
    }

    [Fact]
    public void A_relative_path_is_made_full()
    {
        Assert.Equal(Path.GetFullPath(Path.Combine("x", "y")), RepositoryLocator.NormalizePath(Path.Combine("x", "y") + Path.DirectorySeparatorChar));
    }

    [Fact]
    public void A_root_keeps_its_separator()
    {
        var root = Path.GetPathRoot(Dir)!;

        Assert.Equal(root, RepositoryLocator.NormalizePath(root));
    }

    [Fact]
    public void Surrounding_whitespace_is_trimmed_first()
    {
        Assert.Equal(Dir, RepositoryLocator.NormalizePath("  " + Dir + Path.DirectorySeparatorChar + " \t\n"));
    }
}
