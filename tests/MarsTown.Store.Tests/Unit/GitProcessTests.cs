using System.ComponentModel;
using System.Text;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Unit;

/// <summary>The one way the product starts git: read-only commands, no window, UTF-8 output, and a git that cannot start is a result, not an exception.</summary>
public sealed class GitProcessTests : IDisposable
{
    private readonly FixtureRepo repo = new();

    public void Dispose() => repo.Dispose();

    [Fact]
    public void Git_starts_in_the_directory_with_the_arguments_in_order_redirected_in_utf8_and_without_a_window()
    {
        var start = GitProcess.StartInfo("work", ["rev-parse", "--show-toplevel"]);

        Assert.Equal("git", start.FileName);
        Assert.Equal("work", start.WorkingDirectory);
        Assert.Equal(["rev-parse", "--show-toplevel"], start.ArgumentList);
        Assert.False(start.UseShellExecute);
        Assert.True(start.CreateNoWindow);
        Assert.True(start.RedirectStandardOutput);
        Assert.True(start.RedirectStandardError);
        Assert.Equal(Encoding.UTF8, start.StandardOutputEncoding);
        Assert.Equal(Encoding.UTF8, start.StandardErrorEncoding);
    }

    [Fact]
    public void A_command_gives_its_exit_code_and_its_output_as_git_wrote_it()
    {
        var inside = GitProcess.Shared.Run(repo.MainPath, "rev-parse", "--is-inside-work-tree");
        var outside = GitProcess.Shared.Run(repo.OutsidePath, "rev-parse", "--is-inside-work-tree");

        Assert.Equal(new GitOutput(0, "true\n"), inside);
        Assert.True(inside.Started);
        Assert.NotEqual(0, outside.ExitCode);
        Assert.True(outside.Started);
    }

    [Fact]
    public void A_directory_git_cannot_start_in_is_a_result_that_says_why()
    {
        var result = GitProcess.Shared.Run(Path.Combine(repo.Root, "missing"), "rev-parse", "HEAD");

        Assert.False(result.Started);
        Assert.IsType<Win32Exception>(result.StartError);
        Assert.Equal((-1, string.Empty), (result.ExitCode, result.Output));
    }
}
