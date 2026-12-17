using MarsTown.Cli;
using MarsTown.Colony;
using MarsTown.Colony.Sources;
using MarsTown.Projects.Provisioning;
using MarsTown.Projects.Settings;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Projects.Tests;

/// <summary>
/// T052 (SC-011, SC-012, US8 sc.1 to sc.3, sc.9): the slice-1 end to end on a real, committed git repository shaped like
/// the first real target, and the provisioned hook (D18) reporting a project agent's stop to the project's own store.
/// </summary>
[Trait("Category", "Slow")]
public sealed class StarcrossShapeTests : IDisposable
{
    private readonly FixtureRepo repo = new();
    private readonly string settingsFolder = Path.Combine(Path.GetTempPath(), "marstown-tests", "settings-" + Guid.NewGuid().ToString("N"));

    public StarcrossShapeTests()
    {
        foreach (var agent in new[] { "picard", "hodor", "floyd", "carol", "scrooge", "xavier", "wright", "data", "riker", "troi", "worf" })
        {
            Write($".claude/agents/{agent}.md", $"---\nname: {agent}\ndescription: the project's own {agent}\n---\n\nYou are {agent}.\n");
        }

        Write("docs/Characters.md", "# Characters\n\nThe project's own table.\n");
        Write(".gitignore", "bin/\nobj/\ndev_tools\n");
        Write("specs/001-first/spec.md", "# Feature Specification: First\n\n**Status**: Implemented\n");
        Write("specs/002-second/spec.md", "# Feature Specification: Second\n\n**Status**: Implemented (2026-11-02)\n");
        Write("specs/003-third/spec.md", "# Feature Specification: Third\n\n**Status**: Draft\n");
        FixtureRepo.Git(repo.MainPath, "add", "-A");
        FixtureRepo.Git(repo.MainPath, "-c", "user.name=fixture", "-c", "user.email=fixture@example.invalid", "commit", "-q", "-m", "the project");
    }

    public void Dispose()
    {
        repo.Dispose();
        try
        {
            Directory.Delete(settingsFolder, recursive: true);
        }
        catch (DirectoryNotFoundException)
        {
            // Never created.
        }
    }

    private void Write(string relative, string text)
    {
        var path = Path.Combine(repo.MainPath, relative.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private (int Exit, string[] Lines) Provision(params string[] extra)
    {
        using var output = new StringWriter();
        var clock = new TestClock();
        var environment = new ProjectEnvironment(
            PhysicalProjectFileSystem.Instance,
            new SettingsStore(settingsFolder, PhysicalProjectFileSystem.Instance),
            typeof(MarsTownCommand).Assembly.Location,
            new GitRepositoryProbe(),
            new ColonyStoreProvisioner(clock));
        var exit = MarsTownCommand.Run(["project", "provision", repo.MainPath, .. extra], new StringReader(string.Empty), output, repo.OutsidePath, clock, environment);
        return (exit, output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }

    [Fact]
    public void Provisioning_twice_adds_only_untracked_files_and_the_colony_reads_every_spec()
    {
        var first = Provision();
        var second = Provision();
        var check = Provision("--check");

        Assert.Equal(0, first.Exit);
        Assert.Equal(0, second.Exit);
        Assert.All(second.Lines, l => Assert.Matches("^skipped ", l));
        Assert.All(check.Lines, l => Assert.Matches("^would-skip ", l));
        var status = FixtureRepo.Git(repo.MainPath, "status", "--porcelain", "--untracked-files=all").Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.NotEmpty(status);
        Assert.All(status, line => Assert.StartsWith("??", line, StringComparison.Ordinal));
        Assert.True(File.Exists(repo.DatabasePath));
        Assert.Contains(first.Lines, l => l == "skipped P1 .claude/agents/picard.md exists");
        Assert.Contains(first.Lines, l => l == "skipped P2 docs/Characters.md exists");
        Assert.DoesNotContain(first.Lines, l => l.StartsWith("needs-manual", StringComparison.Ordinal));

        var colony = ColonyOpener.Open(repo.MainPath, new StoreReader(new ColonyStore(RepositoryLocator.Locate(repo.MainPath), new TestClock())));
        Assert.Equal(["001-first", "002-second", "003-third"], colony.Features.Select(f => f.Id));
        Assert.DoesNotContain(colony.Warnings, w => w.Code is "status-unrecognized" or "status-missing");
        Assert.True(File.Exists(Path.Combine(settingsFolder, "settings.json")));
    }

    [Fact]
    public void The_provisioned_hook_fed_a_stop_of_a_project_agent_puts_done_in_the_projects_own_store()
    {
        Assert.Equal(0, Provision().Exit);
        var localAppData = Path.Combine(settingsFolder, "local");
        Directory.CreateDirectory(Path.Combine(localAppData, "MarsTown"));
        File.WriteAllText(
            Path.Combine(localAppData, "MarsTown", "settings.json"),
            new System.Text.Json.Nodes.JsonObject { ["version"] = 1, ["cli"] = typeof(MarsTownCommand).Assembly.Location }.ToJsonString());
        var stdin = new System.Text.Json.Nodes.JsonObject { ["hook_event_name"] = "SubagentStop", ["agent_type"] = "hodor", ["cwd"] = repo.MainPath }.ToJsonString();
        using var other = new FixtureRepo();

        var result = Harness.PowerShell.Run(
            other.MainPath,
            stdin,
            new() { ["LOCALAPPDATA"] = localAppData, ["CLAUDE_PROJECT_DIR"] = repo.MainPath },
            ["-ExecutionPolicy", "Bypass", "-File", Path.Combine(repo.MainPath, ".marstown", "tools", "marstown-hook.ps1"), "done"]);

        Assert.Equal((0, string.Empty), (result.ExitCode, result.Output));
        var rows = new ColonyStore(RepositoryLocator.Locate(repo.MainPath), new TestClock()).History(new HistoryFilter()).Rows;
        Assert.Contains(rows, r => (string?)r["agent"] == "hodor" && (string?)r["kind"] == "done");
        Assert.False(File.Exists(RepositoryLocator.Locate(other.MainPath).DatabasePath));
    }
}
