using MarsTown.Colony.Sources;
using MarsTown.Colony.Tests.Harness;

namespace MarsTown.Colony.Tests.Scenarios;

/// <summary>Pins how the git reader starts git: a folder git cannot start in reads as a failed call, and the output it reads is git's.</summary>
public sealed class GitReaderProcessPinTests : IDisposable
{
    private readonly ColonyFixture fixture = new(git: true);

    public void Dispose() => fixture.Dispose();

    [Fact]
    public void The_status_line_author_is_the_committer_of_the_status_line()
    {
        fixture.WriteFile("spec.md", "# Spec\n\n**Status**: Draft\n");
        fixture.Commit("spec", author: "Ada Pin");

        Assert.Equal("Ada Pin", GitReader.StatusLineAuthor(fixture.Folder, "spec.md"));
    }

    [Fact]
    public void The_current_branch_is_git_s_output_without_its_line_end()
    {
        fixture.WriteFile("a.txt", "a\n");
        fixture.Commit("first");

        Assert.Equal("main", GitReader.Read(fixture.Folder).CurrentBranch);
    }

    [Fact]
    public void A_folder_git_cannot_start_in_reads_as_uncommitted_not_as_an_error()
    {
        var missing = Path.Combine(fixture.Folder, "missing");

        Assert.Equal("uncommitted", GitReader.StatusLineAuthor(missing, "spec.md"));
    }
}
