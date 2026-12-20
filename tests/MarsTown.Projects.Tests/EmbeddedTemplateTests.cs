using System.Text;
using System.Text.RegularExpressions;
using MarsTown.Projects.Provisioning;
using MarsTown.Projects.Tests.Harness;

namespace MarsTown.Projects.Tests;

/// <summary>T024 and T026b (research R6, D5, FR-028, FR-030): the provisioned files and where they point.</summary>
public sealed partial class EmbeddedTemplateTests
{
    private static string Provisioned(string target)
    {
        var f = new ProjectFixture();
        f.Apply();
        return f.Fs.Text(ProjectFixture.P(target));
    }

    [Theory]
    [InlineData(Templates.Picard, ".claude/agents/picard.md")]
    [InlineData(Templates.ReportTemplate, "docs/colony-report-template.md")]
    [InlineData(Templates.LogQuota, "tools/log-quota.ps1")]
    public void The_linked_templates_are_the_repository_files(string template, string source) =>
        Assert.Equal(RepositoryFiles.Bytes(source), Templates.Bytes(template));

    [Fact]
    public void Every_cell_of_the_Picard_row_of_the_trimmed_characters_is_in_the_full_table()
    {
        var row = Encoding.UTF8.GetString(Templates.Bytes(Templates.Characters)).Split('\n').Single(l => l.StartsWith("| Picard |", StringComparison.Ordinal));
        var full = RepositoryFiles.Text("docs/Characters.md");

        Assert.All(row.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries), cell => Assert.Contains(cell, full, StringComparison.Ordinal));
        Assert.Contains("](../.claude/agents/picard.md)", row, StringComparison.Ordinal);
    }

    [Fact]
    public void The_trimmed_characters_has_only_Picard_and_his_rules()
    {
        var text = Encoding.UTF8.GetString(Templates.Bytes(Templates.Characters));

        Assert.Single(text.Split('\n'), l => l.StartsWith("| ", StringComparison.Ordinal) && !l.StartsWith("| Character", StringComparison.Ordinal));
        foreach (var heading in new[] { "## Starting an agent", "## While it works", "## Saving quota", "## Merging", "## Stopping" })
        {
            Assert.Contains(heading, text, StringComparison.Ordinal);
        }

        Assert.Contains("../.marstown/docs/Agent_Project.md", text, StringComparison.Ordinal);
    }

    [Fact]
    public void The_agent_project_facts_say_how_to_report_through_the_shim()
    {
        var text = Encoding.UTF8.GetString(Templates.Bytes(Templates.AgentProject));

        Assert.Contains("## Report to the colony", text, StringComparison.Ordinal);
        Assert.Contains(".marstown/tools/marstown.ps1", text, StringComparison.Ordinal);
        Assert.Contains("colony-report-template.md", text, StringComparison.Ordinal);
        Assert.DoesNotContain("dotnet run", text, StringComparison.Ordinal);
        Assert.DoesNotContain("src/", text, StringComparison.Ordinal);
    }

    [Fact]
    public void The_shim_reads_cli_from_the_settings_and_holds_no_machine_path()
    {
        var text = Encoding.UTF8.GetString(Templates.Bytes(Templates.Shim));

        Assert.Contains(@"MarsTown\settings.json", text, StringComparison.Ordinal);
        Assert.Contains(".cli", text, StringComparison.Ordinal);
        Assert.Contains("MarsTown is not installed on this machine: start MarsTown once", text, StringComparison.Ordinal);
        Assert.DoesNotContain(".project", text, StringComparison.Ordinal);
        Assert.DoesNotContain(".root", text, StringComparison.Ordinal);
    }

    [Fact]
    public void The_gemini_skill_and_instructions_reuse_the_shared_agents_and_marstown_reporting()
    {
        var skill = Encoding.UTF8.GetString(Templates.Bytes(Templates.PicardSkill));
        var gemini = Encoding.UTF8.GetString(Templates.Bytes(Templates.GeminiInstructions));

        Assert.Contains("name: picard-orchestration", skill, StringComparison.Ordinal);
        Assert.Contains(".claude/agents/", skill, StringComparison.Ordinal);
        Assert.Contains("docs/Characters.md", skill, StringComparison.Ordinal);
        Assert.Contains(".marstown/docs/Agent_Project.md", skill, StringComparison.Ordinal);
        Assert.Contains(".marstown/tools/marstown.ps1 report", skill, StringComparison.Ordinal);
        Assert.Contains(".agents/skills/picard-orchestration/SKILL.md", gemini, StringComparison.Ordinal);
        Assert.Contains(".claude/agents/", gemini, StringComparison.Ordinal);
        Assert.Contains(".marstown/docs/Agent_Project.md", gemini, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(Templates.Picard)]
    [InlineData(Templates.Characters)]
    [InlineData(Templates.AgentProject)]
    [InlineData(Templates.ReportTemplate)]
    [InlineData(Templates.Shim)]
    [InlineData(Templates.LogQuota)]
    [InlineData(Templates.Hook)]
    [InlineData(Templates.HookSettings)]
    [InlineData(Templates.PicardSkill)]
    [InlineData(Templates.GeminiInstructions)]
    public void No_template_holds_a_machine_path_or_a_project_name(string template)
    {
        var text = Encoding.UTF8.GetString(Templates.Bytes(template));

        Assert.DoesNotMatch(DrivePath(), text);
        Assert.DoesNotContain(@"C:\Users", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Starcross", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("GitProjects", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void The_copied_quota_tool_names_its_marstown_location()
    {
        var text = Provisioned(".marstown/tools/log-quota.ps1");

        Assert.Contains(".marstown/tools/log-quota.ps1", text, StringComparison.Ordinal);
        Assert.DoesNotMatch(BareToolsPath(), text);
    }

    [Fact]
    public void The_quota_tool_run_from_the_marstown_folder_writes_to_the_projects_dev_tools()
    {
        using var repo = new MarsTown.Store.Tests.Harness.FixtureRepo();
        var tools = Path.Combine(repo.MainPath, ".marstown", "tools");
        Directory.CreateDirectory(tools);
        File.WriteAllText(Path.Combine(tools, "log-quota.ps1"), Provisioned(".marstown/tools/log-quota.ps1"));

        var shown = PowerShell.Run(repo.MainPath, null, null, "-File", Path.Combine(tools, "log-quota.ps1"), "-FiveHourPercent", "1", "-WeeklyPercent", "2", "-ContextTokens", "3", "-ShowPath");

        Assert.Equal(0, shown.ExitCode);
        Assert.Equal(Path.GetFullPath(Path.Combine(repo.MainPath, "dev_tools", "quota.csv")), Path.GetFullPath(shown.Output.Trim()));
    }

    [GeneratedRegex(@"\b[A-Za-z]:\\[A-Za-z]")]
    private static partial Regex DrivePath();

    [GeneratedRegex(@"(?<![\w./])tools/log-quota\.ps1")]
    private static partial Regex BareToolsPath();
}
