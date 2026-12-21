using MarsTown.Carol.Git;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Carol.Tests.Bva;

public sealed class DirtyFilesQuotingTests : IDisposable
{
    private readonly FixtureRepo repo = new();

    public void Dispose() => repo.Dispose();

    // Boundary: a path with whitespace (Windows' default "New Text Document.txt"), which git status --porcelain
    // C-quotes; DirtyFiles is documented to return the paths, not git's quoted form.
    [Fact]
    public void A_dirty_file_whose_name_has_a_space_is_named_by_its_path_without_git_quotes()
    {
        var work = repo.AddWorktree("wt1", "feature-a");
        File.WriteAllText(Path.Combine(work, "New Text Document.txt"), "draft");

        Assert.Equal(["New Text Document.txt"], GitFacts.DirtyFiles(work));
    }
}
