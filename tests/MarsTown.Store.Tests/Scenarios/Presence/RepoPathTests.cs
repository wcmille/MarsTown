using MarsTown.Presence;

namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>017 T003, FR-010: a file counts only as a relative path that stays inside the repository.</summary>
public sealed class RepoPathTests
{
    [Theory]
    [InlineData("src/A.cs", "src/A.cs")]
    [InlineData("./src/A.cs", "src/A.cs")]
    [InlineData("src\\A.cs", "src/A.cs")]
    [InlineData("a/../b.cs", "b.cs")]
    [InlineData("src//x/./A.cs", "src/x/A.cs")]
    [InlineData("README.md", "README.md")]
    public void A_relative_path_inside_the_repository_is_normalized(string path, string expected) =>
        Assert.Equal(expected, RepoPath.Normalize(path));

    [Theory]
    [InlineData("/etc/x")]
    [InlineData("C:\\x")]
    [InlineData("C:x")]
    [InlineData("\\\\server\\share")]
    [InlineData("..\\x")]
    [InlineData("a/../../x")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(".")]
    [InlineData("a/..")]
    [InlineData("src/A\u0007.cs")]
    [InlineData("src/A\n.cs")]
    [InlineData(null)]
    public void Anything_else_is_no_file(string? path) => Assert.Null(RepoPath.Normalize(path));

    [Fact]
    public void A_path_over_512_characters_is_no_file()
    {
        Assert.Null(RepoPath.Normalize(new string('a', 513)));
        Assert.Equal(new string('a', 512), RepoPath.Normalize(new string('a', 512)));
    }
}
