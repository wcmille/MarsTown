using MarsTown.Colony.Sources;

namespace MarsTown.Colony.Tests.Unit;

/// <summary>
/// How many git processes a read of the folder's git state starts: five, and none again while the repository's
/// HEAD, refs and worktrees are as they were. The repository here is a bare <c>.git</c> folder of plain files and the
/// git commands are faked, so nothing runs git.
/// </summary>
public sealed class GitStateReaderProcessCountTests : IDisposable
{
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("marstown-gitstate-");

    private int runs;

    public GitStateReaderProcessCountTests()
    {
        Directory.CreateDirectory(Path.Combine(folder.FullName, ".git", "refs", "heads"));
        File.WriteAllText(Path.Combine(folder.FullName, ".git", "HEAD"), "ref: refs/heads/main\n");
        WriteRef("main", new string('a', 40), new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
    }

    public void Dispose() => folder.Delete(recursive: true);

    [Fact]
    public void A_second_read_of_an_unchanged_repository_runs_no_git()
    {
        var reader = new GitStateReader(Run);

        var first = reader.Read(folder.FullName);
        var second = reader.Read(folder.FullName);

        Assert.Equal(5, runs);
        Assert.Equal("main", second.CurrentBranch);
        Assert.Equal(first.Branches, second.Branches);
    }

    [Fact]
    public void A_moved_ref_makes_the_next_read_run_git_again()
    {
        var reader = new GitStateReader(Run);
        reader.Read(folder.FullName);

        WriteRef("main", new string('b', 40), new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc));
        reader.Read(folder.FullName);

        Assert.Equal(10, runs);
    }

    private void WriteRef(string branch, string commit, DateTime when)
    {
        var path = Path.Combine(folder.FullName, ".git", "refs", "heads", branch);
        File.WriteAllText(path, commit + "\n");
        File.SetLastWriteTimeUtc(path, when);
    }

    private (int ExitCode, string Output) Run(string where, params string[] args)
    {
        runs++;
        return string.Join(' ', args) switch
        {
            "rev-parse --is-inside-work-tree --show-toplevel" => (0, "true\n" + folder.FullName),
            "branch --show-current" => (0, "main"),
            "worktree list --porcelain" => (0, $"worktree {folder.FullName}\nHEAD {new string('a', 40)}\nbranch refs/heads/main\n"),
            var a when a.StartsWith("for-each-ref", StringComparison.Ordinal) => (0, "main\t" + new string('a', 40)),
            var a when a.StartsWith("branch --merged", StringComparison.Ordinal) => (0, "main"),
            _ => (1, string.Empty),
        };
    }
}
