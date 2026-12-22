namespace MarsTown.Aliens.Tests.Floyd;

/// <summary>
/// How many git processes <see cref="GitMainHistory"/> starts on each map refresh: a commit not yet on main is asked
/// about again only when main's tip moves.
/// </summary>
public sealed class GitMainHistoryProcessCountTests
{
    private const string Commit = "c1c1c1c1c1c1c1c";

    private string tip = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";

    private readonly List<string> asked = [];

    [Fact]
    public void A_commit_not_on_main_is_not_asked_about_again_while_the_tip_stays()
    {
        var history = new GitMainHistory("repo", Run);

        Assert.Empty(history.OnMain([Commit])!);
        Assert.Empty(history.OnMain([Commit])!);

        Assert.Equal(1, asked.Count(a => a.StartsWith("merge-base", StringComparison.Ordinal)));
    }

    [Fact]
    public void A_commit_not_on_main_is_asked_about_again_when_the_tip_moves()
    {
        var history = new GitMainHistory("repo", Run);
        Assert.Empty(history.OnMain([Commit])!);

        tip = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";

        Assert.Empty(history.OnMain([Commit])!);
        Assert.Equal(2, asked.Count(a => a.StartsWith("merge-base", StringComparison.Ordinal)));
    }

    [Fact]
    public void Each_refresh_reads_main_with_one_git_process_when_no_commit_is_new()
    {
        var history = new GitMainHistory("repo", Run);
        history.OnMain([Commit]);
        asked.Clear();

        history.OnMain([Commit]);

        Assert.Single(asked);
    }

    private (int ExitCode, string Output) Run(string folder, params string[] args)
    {
        var line = string.Join(' ', args);
        asked.Add(line);
        return args[0] switch
        {
            "merge-base" => (1, string.Empty),
            _ when line.Contains("refs/heads/main", StringComparison.Ordinal) && args[0] == "rev-parse" => (0, tip),
            _ when args[0] == "for-each-ref" => (0, $"refs/heads/main\t{tip}"),
            _ => (1, string.Empty),
        };
    }
}
