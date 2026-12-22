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
    [InlineData("floyd.md", ".claude/agents/floyd.md")]
    [InlineData("carol.md", ".claude/agents/carol.md")]
    [InlineData("scrooge.md", ".claude/agents/scrooge.md")]
    [InlineData("hodor.md", ".claude/agents/hodor.md")]
    [InlineData("xavier.md", ".claude/agents/xavier.md")]
    [InlineData("wright.md", ".claude/agents/wright.md")]
    [InlineData("Agent_Workplaces.md", "docs/Agent_Workplaces.md")]
    [InlineData("Quality_CSharp.md", "docs/Quality_CSharp.md")]
    [InlineData("Agent_Standard.md", "docs/Agent_Standard.md")]
    [InlineData(Templates.ReportTemplate, "docs/colony-report-template.md")]
    [InlineData(Templates.LogQuota, "tools/log-quota.ps1")]
    public void The_linked_templates_are_the_repository_files(string template, string source) =>
        Assert.Equal(RepositoryFiles.Bytes(source), Templates.Bytes(template));

    [Theory]
    [InlineData("Picard", "picard.md")]
    [InlineData("Floyd", "floyd.md")]
    [InlineData("Carol", "carol.md")]
    [InlineData("Scrooge", "scrooge.md")]
    [InlineData("Hodor", "hodor.md")]
    [InlineData("Xavier", "xavier.md")]
    [InlineData("Wright", "wright.md")]
    public void Every_cell_of_each_standard_character_row_is_in_the_full_table(string character, string file)
    {
        var row = Encoding.UTF8.GetString(Templates.Bytes(Templates.Characters)).Split('\n').Single(l => l.StartsWith($"| {character} |", StringComparison.Ordinal));
        var full = RepositoryFiles.Text("docs/Characters.md");

        Assert.All(row.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries), cell => Assert.Contains(cell, full, StringComparison.Ordinal));
        Assert.Contains($"](../.claude/agents/{file})", row, StringComparison.Ordinal);
    }

    [Fact]
    public void The_standard_characters_template_has_the_seven_agents_and_Picards_rules()
    {
        var text = Encoding.UTF8.GetString(Templates.Bytes(Templates.Characters));
        var rows = text.Split('\n').Where(l => l.StartsWith("| ", StringComparison.Ordinal) && !l.StartsWith("| Character", StringComparison.Ordinal)).ToList();

        Assert.Equal(7, rows.Count);
        foreach (var name in new[] { "Picard", "Floyd", "Carol", "Scrooge", "Hodor", "Xavier", "Wright" })
        {
            Assert.Contains(rows, r => r.StartsWith($"| {name} |", StringComparison.Ordinal));
        }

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
    [InlineData("floyd.md")]
    [InlineData("carol.md")]
    [InlineData("scrooge.md")]
    [InlineData("hodor.md")]
    [InlineData("xavier.md")]
    [InlineData("wright.md")]
    [InlineData("Agent_Workplaces.md")]
    [InlineData("Quality_CSharp.md")]
    [InlineData("Agent_Standard.md")]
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
