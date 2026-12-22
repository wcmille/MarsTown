using MarsTown.Projects.Provisioning;
using MarsTown.Projects.Tests.Harness;
using MarsTown.Store;

namespace MarsTown.Projects.Tests;

/// <summary>T022 (US5 sc.1 to sc.3, SC-004, FR-019, FR-020, D3): Apply creates what is missing and never touches what exists.</summary>
public sealed class ProvisioningApplyTests
{
    private readonly ProjectFixture f = new();

    [Fact]
    public void An_empty_repository_gets_every_item_in_the_contract_order()
    {
        var report = f.Apply();

        Assert.True(report.Ok);
        Assert.All(report.Items.Where(i => i.Id != "P7"), i => Assert.Equal(ItemState.Created, i.State));
        Assert.Equal(
            [".claude/agents/picard.md", "docs/Characters.md", ".marstown/docs/Agent_Project.md", ".marstown/docs/colony-report-template.md",
             ".marstown/tools/marstown.ps1", ".marstown/tools/log-quota.ps1", ".marstown/tools/marstown-hook.ps1", ".claude/settings.local.json",
             ".agents/skills/picard-orchestration/SKILL.md", "GEMINI.md",
             ".claude/agents/floyd.md", ".claude/agents/carol.md", ".claude/agents/scrooge.md",
             ".claude/agents/hodor.md", ".claude/agents/xavier.md", ".claude/agents/wright.md",
             "docs/Agent_Workplaces.md", "docs/Quality_CSharp.md", "docs/Agent_Standard.md", ".marstown/manifest.json"],
            f.Fs.Log.Where(e => e.Op == "move").Select(e => e.Path[(ProjectFixture.Project.Length + 1)..].Replace('\\', '/')));
        Assert.Equal(20, report.FilesCreated);
        Assert.Equal(["ensure"], f.Store.Calls);
        Assert.Equal(DatabaseSchema.Current, f.Store.State);
    }

    [Fact]
    public void Picard_and_the_report_template_are_the_repository_files_byte_for_byte()
    {
        f.Apply();

        Assert.Equal(RepositoryFiles.Bytes(".claude/agents/picard.md"), f.Fs.ReadAllBytesQuietly(ProjectFixture.P(".claude/agents/picard.md")));
        Assert.Equal(RepositoryFiles.Bytes("docs/colony-report-template.md"), f.Fs.ReadAllBytesQuietly(ProjectFixture.P(".marstown/docs/colony-report-template.md")));
    }

    [Theory]
    [InlineData(".claude/agents/floyd.md")]
    [InlineData(".claude/agents/carol.md")]
    [InlineData(".claude/agents/scrooge.md")]
    [InlineData(".claude/agents/hodor.md")]
    [InlineData(".claude/agents/xavier.md")]
    [InlineData(".claude/agents/wright.md")]
    [InlineData("docs/Agent_Workplaces.md")]
    [InlineData("docs/Quality_CSharp.md")]
    [InlineData("docs/Agent_Standard.md")]
    public void Standard_agents_and_agent_workplaces_are_the_repository_files_byte_for_byte(string relative)
    {
        f.Apply();

        Assert.Equal(RepositoryFiles.Bytes(relative), f.Fs.ReadAllBytesQuietly(ProjectFixture.P(relative)));
    }

    [Fact]
    public void Existing_standard_agents_and_agent_workplaces_are_skipped_and_never_opened_for_writing()
    {
        var files = new[]
        {
            ("P16", ".claude/agents/floyd.md"),
            ("P17", ".claude/agents/carol.md"),
            ("P18", ".claude/agents/scrooge.md"),
            ("P19", ".claude/agents/hodor.md"),
            ("P20", ".claude/agents/xavier.md"),
            ("P21", ".claude/agents/wright.md"),
            ("P22", "docs/Agent_Workplaces.md"),
            ("P23", "docs/Quality_CSharp.md"),
            ("P24", "docs/Agent_Standard.md"),
        };
        var versions = new Dictionary<string, int>();
        foreach (var (_, path) in files)
        {
            f.Fs.AddFile(ProjectFixture.P(path), $"our own {path}\r\n");
            versions[path] = f.Fs.VersionOf(ProjectFixture.P(path));
        }

        var report = f.Apply();

        Assert.True(report.Ok);
        foreach (var (id, path) in files)
        {
            Assert.Equal($"our own {path}\r\n", f.Fs.Text(ProjectFixture.P(path)));
            Assert.Equal(versions[path], f.Fs.VersionOf(ProjectFixture.P(path)));
            Assert.DoesNotContain(f.Fs.Changed, p => string.Equals(p, ProjectFixture.P(path), StringComparison.OrdinalIgnoreCase));
            Assert.Equal("skipped", report.Items.Single(i => i.Id == id && i.Target == path).Result);
        }
    }

    [Fact]
    public void A_created_line_gives_the_size_and_the_hash_prefix()
    {
        var report = f.Apply();

        var picard = report.Items.Single(i => i.Id == "P1");
        var bytes = RepositoryFiles.Bytes(".claude/agents/picard.md");
        Assert.Equal($"created P1 .claude/agents/picard.md {bytes.Length} bytes, sha256 {Templates.Sha256(bytes)[..12]}", picard.Line(plan: false));
    }

    [Fact]
    public void The_projects_own_Picard_and_Characters_are_skipped_and_never_opened_for_writing()
    {
        f.Fs.AddFile(ProjectFixture.P(".claude/agents/picard.md"), "our own Picard\r\n");
        f.Fs.AddFile(ProjectFixture.P("docs/Characters.md"), "our own characters\r\n");
        var picard = f.Fs.VersionOf(ProjectFixture.P(".claude/agents/picard.md"));

        var report = f.Apply();

        Assert.True(report.Ok);
        Assert.Equal("our own Picard\r\n", f.Fs.Text(ProjectFixture.P(".claude/agents/picard.md")));
        Assert.Equal("our own characters\r\n", f.Fs.Text(ProjectFixture.P("docs/Characters.md")));
        Assert.Equal(picard, f.Fs.VersionOf(ProjectFixture.P(".claude/agents/picard.md")));
        Assert.DoesNotContain(f.Fs.Changed, p => p.EndsWith("picard.md", StringComparison.OrdinalIgnoreCase) || p.EndsWith("Characters.md", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(["skipped", "skipped"], report.Items.Where(i => i.Id is "P1" or "P2").Select(i => i.Result));
    }

    [Fact]
    public void The_projects_own_Gemini_skill_and_instructions_are_skipped_and_never_opened_for_writing()
    {
        f.Fs.AddFile(ProjectFixture.P(".agents/skills/picard-orchestration/SKILL.md"), "our own skill\r\n");
        f.Fs.AddFile(ProjectFixture.P("GEMINI.md"), "our own gemini instructions\r\n");
        var skillVersion = f.Fs.VersionOf(ProjectFixture.P(".agents/skills/picard-orchestration/SKILL.md"));
        var geminiVersion = f.Fs.VersionOf(ProjectFixture.P("GEMINI.md"));

        var report = f.Apply();

        Assert.True(report.Ok);
        Assert.Equal("our own skill\r\n", f.Fs.Text(ProjectFixture.P(".agents/skills/picard-orchestration/SKILL.md")));
        Assert.Equal("our own gemini instructions\r\n", f.Fs.Text(ProjectFixture.P("GEMINI.md")));
        Assert.Equal(skillVersion, f.Fs.VersionOf(ProjectFixture.P(".agents/skills/picard-orchestration/SKILL.md")));
        Assert.Equal(geminiVersion, f.Fs.VersionOf(ProjectFixture.P("GEMINI.md")));
        Assert.DoesNotContain(f.Fs.Changed, p => p.EndsWith("SKILL.md", StringComparison.OrdinalIgnoreCase) || p.EndsWith("GEMINI.md", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(["skipped", "skipped"], report.Items.Where(i => i.Id is "P14" or "P15").Select(i => i.Result));
    }

    [Fact]
    public void A_second_run_writes_nothing()
    {
        f.Apply();
        f.Fs.Log.Clear();
        f.Store.Calls.Clear();

        var report = f.Apply();

        Assert.True(report.Ok);
        Assert.DoesNotContain(f.Fs.Log, e => e.Op is not ("read" or "length"));
        Assert.Empty(f.Store.Calls);
        Assert.All(report.Items.Where(i => i.Id != "P7"), i => Assert.Equal("skipped", i.Result));
        Assert.Equal(0, report.FilesCreated);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("bin/\n")]
    [InlineData("dev_tools/\n.marstown/\n")]
    public void The_gitignore_is_never_opened_for_writing(string? gitignore)
    {
        if (gitignore is not null)
        {
            f.Fs.AddFile(ProjectFixture.P(".gitignore"), gitignore);
        }

        var report = f.Apply();

        Assert.DoesNotContain(f.Fs.Changed, p => p.EndsWith(".gitignore", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(gitignore is null, !f.Fs.FileExists(ProjectFixture.P(".gitignore")));
        Assert.Equal(gitignore == "dev_tools/\n.marstown/\n" ? ["skipped"] : ["needs-manual"],
            report.Items.Where(i => i.Id == "P7").Select(i => i.Result));
    }

    [Fact]
    public void An_older_database_is_migrated_by_the_store_and_reported_skipped()
    {
        f.Store.State = DatabaseSchema.Older;

        var report = f.Apply();

        Assert.Equal(["ensure"], f.Store.Calls);
        var store = report.Items.Single(i => i.Id == "P9");
        Assert.Equal("skipped", store.Result);
        Assert.Contains("migrated", store.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void Only_the_gitignore_is_read_and_the_probe_is_the_only_process()
    {
        f.Fs.AddFile(ProjectFixture.P(".gitignore"), "bin/\n");
        f.Fs.AddFile(ProjectFixture.P("docs/Characters.md"), "ours");

        f.Apply();

        Assert.Equal([ProjectFixture.P(".gitignore")], f.Fs.Log.Where(e => e.Op is "read" or "length" && !e.Path.Contains(".marstown-tmp", StringComparison.Ordinal)).Select(e => e.Path).Distinct());
        Assert.Equal(1, f.Probe.Calls);
    }
}
