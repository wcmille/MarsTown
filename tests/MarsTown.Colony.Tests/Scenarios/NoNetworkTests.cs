using System.Text.RegularExpressions;
namespace MarsTown.Colony.Tests.Scenarios;

/// <summary>
/// T036 (FR-001, FR-009, FR-016, FR-020): the Colony assembly uses no network and no API key, and starts no process but
/// read-only <c>git</c>. Checked on the built assembly's references and on its source.
/// </summary>
public sealed partial class NoNetworkTests
{
    /// <summary>The git calls the reader may make: verb, and for <c>branch</c> and <c>worktree</c> the read-only form.</summary>
    private static readonly string[] ReadOnlyGit = ["rev-parse", "branch --show-current", "branch --merged", "worktree list", "for-each-ref", "blame"];

    private static bool IsReadOnly(string call) =>
        ReadOnlyGit.Contains(call) || ReadOnlyGit.Contains(call.Split(' ')[0]);

    private static string Source(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !Directory.Exists(Path.Combine(dir.FullName, "src", "MarsTown.Colony")))
        {
            dir = dir.Parent;
        }

        return Path.Combine(dir?.FullName ?? throw new InvalidOperationException("source not found"), relative);
    }

    private static IEnumerable<string> ColonySource() =>
        Directory.EnumerateFiles(Source(Path.Combine("src", "MarsTown.Colony")), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                        && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal));

    [Fact]
    public void The_assembly_references_no_network_or_ai_assembly()
    {
        var references = typeof(ColonyOpener).Assembly.GetReferencedAssemblies().Select(r => r.Name!).ToList();

        Assert.Contains("MarsTown.Store", references);
        Assert.DoesNotContain(references, r => r.StartsWith("System.Net", StringComparison.Ordinal)
            || r.Contains("Http", StringComparison.OrdinalIgnoreCase) || r.Contains("Anthropic", StringComparison.OrdinalIgnoreCase));
        // FR-001: headless, no UI assembly.
        Assert.DoesNotContain(references, r => r.StartsWith("MonoGame", StringComparison.Ordinal)
            || r.StartsWith("System.Windows", StringComparison.Ordinal) || r.StartsWith("PresentationFramework", StringComparison.Ordinal)
            || r.StartsWith("MarsTown.Game", StringComparison.Ordinal) || r.StartsWith("MarsTown.App", StringComparison.Ordinal)
            || r.StartsWith("MarsTown.Scene", StringComparison.Ordinal));
    }

    [Fact]
    public void The_source_has_no_network_api_key_environment_or_ai_call()
    {
        var hits = ColonySource()
            .SelectMany(f => NetworkOrAi().Matches(File.ReadAllText(f)).Select(m => $"{Path.GetFileName(f)}: {m.Value}"))
            .ToList();

        Assert.Empty(hits);
    }

    [Fact]
    public void The_colony_starts_no_process_itself_and_the_git_reader_s_git_calls_are_read_only()
    {
        var starters = ColonySource().Where(f => StartsAProcess().IsMatch(File.ReadAllText(f)));
        var reader = File.ReadAllText(Source(Path.Combine("src", "MarsTown.Colony", "Sources", "GitReader.cs")));
        var calls = GitCall().Matches(reader).Select(m => string.Join(' ', m.Groups[1].Captures.Select(c => c.Value).Take(2)).Trim()).ToList();

        Assert.Empty(starters.Select(Path.GetFileName));
        Assert.NotEmpty(calls);
        Assert.All(calls, call => Assert.True(IsReadOnly(call), $"git call '{call}' is not on the read-only list"));
        Assert.DoesNotMatch(GitWrite(), string.Concat(ColonySource().Select(File.ReadAllText)));
    }

    [Fact]
    public void The_git_reader_starts_git_through_the_store_s_git_process_which_opens_no_console_window()
    {
        // The game is a windowed app: a git started without CreateNoWindow flashes a console window on every read.
        // Store's GitProcessTests pin that GitProcess starts git with no window.
        var reader = File.ReadAllText(Source(Path.Combine("src", "MarsTown.Colony", "Sources", "GitReader.cs")));

        // The runner is a parameter (an IGitProcess); the reader's default, used by Read, Run and StatusLineAuthor, is Store's.
        Assert.Contains("Default = Runner(Store.GitProcess.Shared)", reader);
        Assert.Contains("StatusLineAuthor(folder, relativePath, Store.GitProcess.Shared)", reader);
    }

    [GeneratedRegex(@"ProcessStartInfo|Process\.Start")]
    private static partial Regex StartsAProcess();

    [GeneratedRegex(@"https?://|HttpClient|WebRequest|WebClient|Socket|System\.Net|api[_-]?key|ANTHROPIC|Anthropic|OpenAI|GetEnvironmentVariable", RegexOptions.IgnoreCase)]
    private static partial Regex NetworkOrAi();

    [GeneratedRegex(@"\b[Rr]un\(\s*folder\s*(?:,\s*""([a-z-]+)"")+")]
    private static partial Regex GitCall();

    [GeneratedRegex(@"""(commit|merge|push|pull|fetch|rebase|reset|checkout|switch|add|rm|tag|clone|stash|prune|remove|move)""")]
    private static partial Regex GitWrite();
}
