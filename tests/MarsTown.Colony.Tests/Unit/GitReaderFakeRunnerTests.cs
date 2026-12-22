using System.ComponentModel;
using MarsTown.Colony.Sources;
using MarsTown.Store;

namespace MarsTown.Colony.Tests.Unit;

/// <summary>The git reader reads through any <see cref="IGitProcess"/>: here a fake, so nothing runs git.</summary>
public sealed class GitReaderFakeRunnerTests
{
    private const string Folder = @"C:\nowhere\project";

    [Fact]
    public void The_runner_keeps_git_s_exit_code_and_trims_its_output()
    {
        var git = new FakeGit(_ => new GitOutput(3, "  main\r\n"));

        Assert.Equal((3, "main"), GitReader.Runner(git)(Folder, "branch", "--show-current"));
        Assert.Equal([(Folder, "branch --show-current")], git.Calls);
    }

    [Fact]
    public void A_git_that_did_not_start_reads_as_a_failed_call_with_no_output()
    {
        var git = new FakeGit(_ => new GitOutput(-1, "ignored", new Win32Exception("no git")));

        Assert.Equal((-1, string.Empty), GitReader.Runner(git)(Folder, "rev-parse", "HEAD"));
    }

    [Fact]
    public void The_status_line_author_is_read_from_blame_through_the_given_git()
    {
        var git = new FakeGit(_ => new GitOutput(0, $"{new string('a', 40)} 3 3 1\nauthor Ada Fake\nauthor-mail <ada@example.invalid>\n"));

        Assert.Equal("Ada Fake", GitReader.StatusLineAuthor(Folder, "specs/001-a/spec.md", git));
        Assert.Equal([(Folder, "blame --porcelain -L /^\\*\\*Status\\*\\*:/,+1 -- specs/001-a/spec.md")], git.Calls);
    }

    [Fact]
    public void A_status_line_not_yet_committed_or_a_failed_blame_reads_as_uncommitted()
    {
        var uncommitted = new FakeGit(_ => new GitOutput(0, $"{new string('0', 40)} 3 3 1\nauthor Not Committed Yet\n"));
        var failed = new FakeGit(_ => new GitOutput(128, "author Someone\n"));

        Assert.Equal("uncommitted", GitReader.StatusLineAuthor(Folder, "spec.md", uncommitted));
        Assert.Equal("uncommitted", GitReader.StatusLineAuthor(Folder, "spec.md", failed));
    }

    [Fact]
    public void A_state_reader_built_on_the_runner_reads_the_branch_through_the_given_git()
    {
        var git = new FakeGit(args => string.Join(' ', args) switch
        {
            "rev-parse --is-inside-work-tree --show-toplevel" => new GitOutput(0, $"true\n{Folder}\n"),
            "branch --show-current" => new GitOutput(0, "feature\n"),
            _ => new GitOutput(0, string.Empty),
        });

        var state = new GitStateReader(GitReader.Runner(git)).Read(Folder);

        Assert.Equal("feature", state.CurrentBranch);
    }

    private sealed class FakeGit(Func<string[], GitOutput> answer) : IGitProcess
    {
        public List<(string Directory, string Args)> Calls { get; } = [];

        public GitOutput Run(string directory, params string[] args)
        {
            Calls.Add((directory, string.Join(' ', args)));
            return answer(args);
        }
    }
}
