using MarsTown.Projects.Tests.Harness;

namespace MarsTown.Projects.Tests;

/// <summary>T026 (US5 sc.7, FR-015, FR-020): provisioning runs nothing of the project and reads none of it as code.</summary>
public sealed class ProvisioningSafetyTests
{
    [Fact]
    public void Hooks_scripts_and_agent_text_of_the_project_are_not_read()
    {
        var f = new ProjectFixture();
        f.Fs.AddFile(ProjectFixture.P(".git/hooks/pre-commit"), "#!/bin/sh\ncalc.exe\n");
        f.Fs.AddFile(ProjectFixture.P("tools/marstown.ps1"), "Start-Process calc\n");
        f.Fs.AddFile(ProjectFixture.P(".claude/agents/picard.md"), "---\nname: picard\n---\n$(calc)\n");

        var report = f.Apply();

        Assert.True(report.Ok);
        Assert.DoesNotContain(f.Fs.Log, e => e.Op is "read" or "length");
        Assert.Equal(1, f.Probe.Calls);
        Assert.Equal("$(calc)\n", f.Fs.Text(ProjectFixture.P(".claude/agents/picard.md"))[^8..]);
        Assert.Equal("Start-Process calc\n", f.Fs.Text(ProjectFixture.P("tools/marstown.ps1")));
        Assert.DoesNotContain(f.Fs.Changed, p => p.StartsWith(ProjectFixture.P("tools") + "\\", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void The_library_starts_no_process_and_has_no_git_write()
    {
        var sources = Directory.EnumerateFiles(RepositoryFiles.Path("src/MarsTown.Projects"), "*.cs", SearchOption.AllDirectories)
            .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .ToList();

        Assert.NotEmpty(sources);
        Assert.All(sources, path =>
        {
            var text = File.ReadAllText(path);
            Assert.DoesNotContain("Process", text, StringComparison.Ordinal);
            Assert.DoesNotContain("\"commit\"", text, StringComparison.Ordinal);
            Assert.DoesNotContain("\"add\"", text, StringComparison.Ordinal);
            Assert.DoesNotContain("\"push\"", text, StringComparison.Ordinal);
        });
    }
}
