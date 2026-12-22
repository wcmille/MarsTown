using MarsTown.Farm.Adapters;
using MarsTown.Farm.Runners;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Farm.Tests.Scenarios;

/// <summary>
/// How the farm starts a program, through the two classes that do: <see cref="FastTestRunner"/> (over the runners'
/// process run) and <see cref="FolderGitHead"/>. <c>git</c> stands in for <c>dotnet</c>: a repository alias named
/// <c>test</c> only exists when the program runs in that repository, and it sees the arguments in order.
/// </summary>
public sealed class ProcessStartTests : IDisposable
{
    private const string Trx = """
        <TestRun xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010">
          <Results>
            <UnitTestResult testName="Pin.Red" outcome="Failed" />
            <UnitTestResult testName="Pin.Green" outcome="Passed" />
          </Results>
        </TestRun>
        """;

    private readonly FixtureRepo repo = new();

    public void Dispose() => repo.Dispose();

    [Fact]
    public async Task The_test_run_starts_the_program_in_the_repository_with_the_arguments_in_order()
    {
        File.WriteAllText(Path.Combine(repo.MainPath, "pin.trx"), Trx);
        FixtureRepo.Git(repo.MainPath, "config", "alias.test", """!f() { [ "$1 $2 $3 $4 $5" = "--filter Category!=Slow --logger trx --results-directory" ] && cp pin.trx "$6/pin.trx"; }; f""");

        var result = await new FastTestRunner("git").RunAsync(repo.MainPath, CancellationToken.None);

        Assert.True(result.Readable, result.Message);
        Assert.Equal([new TestOutcome("Pin.Green", TestColor.Green), new TestOutcome("Pin.Red", TestColor.Red)], result.Tests);
    }

    [Fact]
    public async Task The_test_run_passes_on_the_exit_code_of_a_program_that_writes_no_results()
    {
        FixtureRepo.Git(repo.MainPath, "config", "alias.test", "!f() { exit 3; }; f");

        var result = await new FastTestRunner("git").RunAsync(repo.MainPath, CancellationToken.None);

        Assert.False(result.Readable);
        Assert.Equal("dotnet test wrote no results (exit code 3)", result.Message);
    }

    [Fact]
    public async Task A_program_that_does_not_exist_is_an_unreadable_run_that_names_it()
    {
        var result = await new FastTestRunner("marstown-no-such-program").RunAsync(repo.MainPath, CancellationToken.None);

        Assert.False(result.Readable);
        Assert.StartsWith("marstown-no-such-program not found: ", result.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void The_git_head_runs_git_in_its_folder_and_trims_the_commit()
    {
        var commit = FixtureRepo.Git(repo.MainPath, "rev-parse", "HEAD");

        Assert.Equal(new GitHead(commit, Clean: true), new FolderGitHead(repo.MainPath).Read());
        Assert.Null(new FolderGitHead(repo.OutsidePath).Read());
    }

    [Fact]
    public void The_git_head_of_a_folder_that_does_not_exist_is_null()
    {
        Assert.Null(new FolderGitHead(Path.Combine(repo.Root, "missing")).Read());
    }

    [Fact]
    public void The_git_head_trims_git_s_output_and_is_null_when_git_cannot_start()
    {
        var clean = new FakeGit(new GitOutput(0, "abc123\r\n"), new GitOutput(0, "\r\n"));
        var missing = new FakeGit(new GitOutput(-1, string.Empty, new InvalidOperationException("no git")));

        Assert.Equal(new GitHead("abc123", Clean: true), new FolderGitHead("work", clean).Read());
        Assert.Equal(["work: rev-parse HEAD", "work: status --porcelain"], clean.Calls);
        Assert.Null(new FolderGitHead("work", missing).Read());
    }

    private sealed class FakeGit(params GitOutput[] results) : IGitProcess
    {
        private readonly Queue<GitOutput> results = new(results);

        public List<string> Calls { get; } = [];

        public GitOutput Run(string directory, params string[] args)
        {
            Calls.Add($"{directory}: {string.Join(' ', args)}");
            return results.Dequeue();
        }
    }
}
