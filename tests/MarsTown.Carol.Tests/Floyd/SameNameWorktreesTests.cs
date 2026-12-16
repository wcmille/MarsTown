using MarsTown.Carol.Git;
using MarsTown.Colony.Sources;

namespace MarsTown.Carol.Tests.Floyd;

public sealed class SameNameWorktreesTests
{
    [Fact]
    public void Two_worktrees_with_the_same_folder_name_keep_their_own_paths_and_branches()
    {
        var state = new GitState(
            true,
            "C:/repo",
            "main",
            [
                new WorktreeEntry("C:/repo", "main", false),
                new WorktreeEntry("C:/one/work", "b1", true),
                new WorktreeEntry("C:/two/work", "b2", true),
            ],
            [],
            null,
            new HashSet<string>());
        var facts = new RepoFacts(
            true,
            "C:/repo",
            null,
            [new LinkedWorktree("C:/one/work", "b1", null, null, true), new LinkedWorktree("C:/two/work", "b2", null, null, true)],
            [],
            new HashSet<string>(),
            "main")
        { State = state };

        var entries = TrashDeriver.Derive(facts);

        Assert.Equal(["C:/one/work", "C:/two/work"], entries.Select(e => e.Path));
        Assert.Equal(["b1", "b2"], entries.Select(e => e.Branch));
    }
}
