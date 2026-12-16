using System.Text.RegularExpressions;
using MarsTown.Aliens.Tests.Harness;
using MarsTown.Store;

namespace MarsTown.Aliens.Tests;

/// <summary>
/// T035 (FR-013): MarsTown.Aliens starts no process, runs no git, uses no network and stays headless; only the
/// lost-alien closer writes to the store, and reading leaves the database as it was.
/// </summary>
public sealed partial class NoSideEffectsTests
{
    private static string RepoPath(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !Directory.Exists(Path.Combine(dir.FullName, "src", "MarsTown.Aliens")))
        {
            dir = dir.Parent;
        }

        return Path.Combine(dir?.FullName ?? throw new InvalidOperationException("source not found"), relative);
    }

    private static IEnumerable<string> Source() =>
        Directory.EnumerateFiles(RepoPath(Path.Combine("src", "MarsTown.Aliens")), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                        && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal));

    [Fact]
    public void The_assembly_references_only_the_store_the_colony_and_the_runtime()
    {
        var references = typeof(AlienProjector).Assembly.GetReferencedAssemblies().Select(r => r.Name!).ToList();

        Assert.Contains("MarsTown.Store", references);
        Assert.All(references, r => Assert.True(
            r is "MarsTown.Store" or "MarsTown.Colony" || (r.StartsWith("System.", StringComparison.Ordinal) && !r.StartsWith("System.Net", StringComparison.Ordinal)),
            $"unexpected reference {r}"));
    }

    [Fact]
    public void The_source_starts_no_process_runs_no_git_and_calls_no_network()
    {
        var hits = Source()
            .SelectMany(f => Forbidden().Matches(File.ReadAllText(f)).Select(m => $"{Path.GetFileName(f)}: {m.Value}"))
            .ToList();

        Assert.Empty(hits);
    }

    [Fact]
    public void Only_the_main_history_port_runs_git_and_only_read_only_verbs()
    {
        // 009 US6 (T066): GitMainHistory asks whether fix commits are on main; nothing else in the library runs git.
        var runners = Source().Where(f => File.ReadAllText(f).Contains("GitReader.Run", StringComparison.Ordinal)).Select(Path.GetFileName);
        var verbs = GitVerb().Matches(File.ReadAllText(RepoPath(Path.Combine("src", "MarsTown.Aliens", "GitMainHistory.cs")))).Select(m => m.Groups[1].Value);

        Assert.Equal(["GitMainHistory.cs"], runners);
        Assert.Equal(["rev-parse", "merge-base"], verbs);
    }

    [Fact]
    public void Only_the_lost_alien_closer_writes_to_the_store()
    {
        var writers = Source().Where(f => StoreWrite().IsMatch(File.ReadAllText(f))).Select(Path.GetFileName);

        Assert.Equal(["LostAlienCloser.cs"], writers);
    }

    [Fact]
    public void Reading_and_projecting_leave_the_database_as_it_was()
    {
        using var s = new AlienStore();
        s.Report(Reports.Started());
        s.Report(Reports.BugFound(new Bug("B1"), new Bug("B2", Test: "N.C.A")));
        s.Report(Reports.GameResults(1, new Result("N.C.A", "red")));
        SqliteFiles.Checkpoint(s.Worktree().DatabasePath);
        var before = File.ReadAllBytes(s.Worktree().DatabasePath);
        var count = s.Store().History(new HistoryFilter()).Rows.Count;

        var colony = AlienProjector.Project(StoreEventReader.Read(s.Store()));
        AlienSiteLayout.Build(colony);
        SqliteFiles.Checkpoint(s.Worktree().DatabasePath);

        Assert.Equal(before, File.ReadAllBytes(s.Worktree().DatabasePath));
        Assert.Equal(count, s.Store().History(new HistoryFilter()).Rows.Count);
    }

    [GeneratedRegex(@"ProcessStartInfo|Process\.Start|\bgit\b|HttpClient|System\.Net|Socket|GetEnvironmentVariable|File\.(Write|Delete|Move|Copy)|Directory\.(Delete|Move)", RegexOptions.IgnoreCase)]
    private static partial Regex Forbidden();

    [GeneratedRegex(@"GitReader\.Run\(\s*Folder\s*,\s*""([a-z-]+)""")]
    private static partial Regex GitVerb();

    [GeneratedRegex(@"\.Report\(")]
    private static partial Regex StoreWrite();
}
