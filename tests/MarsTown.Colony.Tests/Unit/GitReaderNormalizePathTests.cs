using MarsTown.Colony.Sources;

namespace MarsTown.Colony.Tests.Unit;

/// <summary>
/// How the git reader writes a path git gave it: full, with the platform's separators, no trailing separator except
/// at a root, and its text otherwise as git wrote it (surrounding whitespace is part of the path).
/// </summary>
public sealed class GitReaderNormalizePathTests
{
    private static readonly string Dir = Path.Combine(Path.GetTempPath(), "marstown-paths", "a");

    [Fact]
    public void A_trailing_separator_is_removed()
    {
        Assert.Equal(Dir, GitReader.NormalizePath(Dir + Path.DirectorySeparatorChar));
        Assert.Equal(Dir, GitReader.NormalizePath(Dir + Path.AltDirectorySeparatorChar));
    }

    [Fact]
    public void A_relative_path_is_made_full()
    {
        Assert.Equal(Path.GetFullPath(Path.Combine("x", "y")), GitReader.NormalizePath(Path.Combine("x", "y") + Path.DirectorySeparatorChar));
    }

    [Fact]
    public void A_root_keeps_its_separator()
    {
        var root = Path.GetPathRoot(Dir)!;

        Assert.Equal(root, GitReader.NormalizePath(root));
    }

    [Fact]
    public void Surrounding_whitespace_is_kept_as_part_of_the_path()
    {
        var withTab = Dir + "\t";

        Assert.Equal(Path.GetFullPath(withTab), GitReader.NormalizePath(withTab));
        Assert.NotEqual(Dir, GitReader.NormalizePath(withTab));
    }
}
