using MarsTown.Colony.Sources;
using MarsTown.Colony.Tests.Harness;

namespace MarsTown.Colony.Tests.Scenarios;

/// <summary>Pins how the git reader turns git's output into lines: every line counts, a one-letter branch name too, and no empty line becomes a branch name.</summary>
public sealed class GitOutputLinesPinTests : IDisposable
{
    private readonly ColonyFixture fixture = new(git: true);

    public void Dispose() => fixture.Dispose();

    [Fact]
    public void The_merged_branches_are_exactly_the_branch_names_git_lists_including_a_one_letter_name()
    {
        fixture.WriteFile("a.txt", "a\n");
        fixture.Commit("first");
        fixture.AddBranch("done");
        fixture.AddBranch("x");

        var git = GitReader.Read(fixture.Folder);

        Assert.Equal(["done", "main", "x"], git.Merged.Order(StringComparer.Ordinal));
        Assert.Equal(["done", "main", "x"], git.Branches.Select(b => b.Name).Order(StringComparer.Ordinal));
    }
}
