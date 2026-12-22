using System.ComponentModel;

namespace MarsTown.Store.Tests.Unit;

/// <summary>The locator over a fake git: carriage returns are dropped, and a git that cannot start is a store error.</summary>
public sealed class RepositoryLocatorGitTests
{
    private sealed class FakeGit(params GitOutput[] results) : IGitProcess
    {
        private readonly Queue<GitOutput> results = new(results);

        public List<string> Calls { get; } = [];

        public GitOutput Run(string directory, params string[] args)
        {
            Calls.Add(string.Join(' ', args));
            return results.Dequeue();
        }
    }

    private static string Here => Path.GetFullPath(".");

    [Fact]
    public void Git_s_carriage_returns_do_not_reach_the_paths_or_the_branch()
    {
        var git = new FakeGit(new GitOutput(0, $"{Here}\r\n{Here}\r\nrefs/heads/feat\r\n"));

        Assert.Equal(new RepositoryInfo(RepositoryLocator.FullPath(Here), RepositoryLocator.FullPath(Here), "feat"), RepositoryLocator.Locate(Here, git));
        Assert.Single(git.Calls);
    }

    [Fact]
    public void A_head_with_no_commit_asks_git_for_its_branch_name()
    {
        var git = new FakeGit(new GitOutput(128, $"{Here}\n{Here}\n"), new GitOutput(0, "trunk\r\n"));

        Assert.Equal("trunk", RepositoryLocator.Locate(Here, git).Branch);
        Assert.Equal("symbolic-ref --short -q HEAD", git.Calls[1]);
    }

    [Fact]
    public void A_git_that_is_not_on_the_path_is_a_store_error_that_keeps_the_cause()
    {
        var missing = new Win32Exception(2);
        var git = new FakeGit(new GitOutput(-1, string.Empty, missing));

        var error = Assert.Throws<StoreException>(() => RepositoryLocator.Locate(Here, git));

        Assert.Equal("git was not found on the PATH", error.Message);
        Assert.Same(missing, error.InnerException);
    }

    [Fact]
    public void A_git_that_could_not_be_started_otherwise_is_a_store_error_too()
    {
        var git = new FakeGit(new GitOutput(-1, string.Empty, new InvalidOperationException("no process")));

        Assert.Equal("git could not be started", Assert.Throws<StoreException>(() => RepositoryLocator.Locate(Here, git)).Message);
    }
}
