using System.Text.RegularExpressions;
using MarsTown.Cli;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Constraints;

/// <summary>
/// No network, no API key, no AI and no git writes (FR-006, FR-015, FR-016): checked on the built assemblies'
/// references and on the product source.
/// </summary>
public sealed partial class NoNetworkTests
{
    [Theory]
    [InlineData("MarsTown.Store")]
    [InlineData("marstown")]
    public void The_library_and_command_reference_no_network_assembly(string assembly)
    {
        var product = new[] { typeof(ColonyStore).Assembly, typeof(MarsTownCommand).Assembly }.Single(a => a.GetName().Name == assembly);
        var references = product.GetReferencedAssemblies().Select(r => r.Name!).ToList();

        Assert.Contains("System.Runtime", references);
        Assert.DoesNotContain(references, r =>
            r.StartsWith("System.Net", StringComparison.Ordinal) || r.Contains("Http", StringComparison.OrdinalIgnoreCase)
            || r.Contains("Anthropic", StringComparison.OrdinalIgnoreCase) || r.Contains("OpenAI", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void The_product_source_has_no_network_api_key_or_ai_call()
    {
        var hits = ProductSource()
            .SelectMany(f => NetworkOrAi().Matches(File.ReadAllText(f)).Select(m => $"{Path.GetFileName(f)}: {m.Value}"))
            .ToList();

        Assert.Empty(hits);
    }

    [Fact]
    public void Only_the_git_process_starts_a_process_and_the_repository_locator_runs_only_read_only_git_commands()
    {
        var starters = ProductSource().Where(f => File.ReadAllText(f).Contains("ProcessStartInfo", StringComparison.Ordinal));
        var locator = File.ReadAllText(RepoFiles.PathOf(Path.Combine("src", "MarsTown.Store", "RepositoryLocator.cs")));
        var gitVerbs = GitCall().Matches(locator).Select(m => m.Groups[1].Value).ToList();

        Assert.Equal(new[] { "GitProcess.cs" }, starters.Select(Path.GetFileName));
        Assert.DoesNotMatch(GitWrite(), File.ReadAllText(RepoFiles.PathOf(Path.Combine("src", "MarsTown.Store", "GitProcess.cs"))));
        Assert.Equal(new[] { "rev-parse", "symbolic-ref" }, gitVerbs);
        Assert.DoesNotMatch(GitWrite(), locator);
    }

    private static IEnumerable<string> ProductSource() =>
        new[] { "MarsTown.Store", "MarsTown.Cli" }.SelectMany(project => Directory.EnumerateFiles(RepoFiles.PathOf(Path.Combine("src", project)), "*.*", SearchOption.AllDirectories))
            .Where(f => (f.EndsWith(".cs", StringComparison.Ordinal) || f.EndsWith(".sql", StringComparison.Ordinal))
                        && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                        && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal));

    [GeneratedRegex(@"https?://|HttpClient|WebRequest|WebClient|Socket|System\.Net|api[_-]?key|ANTHROPIC|Anthropic|\bclaude\b|OpenAI|GetEnvironmentVariable", RegexOptions.IgnoreCase)]
    private static partial Regex NetworkOrAi();

    [GeneratedRegex(@"RunGit(?:Output)?\(\s*git\s*,\s*directory\s*,\s*""([a-z-]+)""")]
    private static partial Regex GitCall();

    [GeneratedRegex(@"""(commit|merge|push|pull|fetch|rebase|reset|checkout|switch|add|rm|tag|clone|stash|worktree)""")]
    private static partial Regex GitWrite();
}
