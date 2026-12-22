using MarsTown.Projects.Provisioning;
using MarsTown.Projects.Tests.Harness;
using MarsTown.Store;

namespace MarsTown.Projects.Tests;

/// <summary>T020 (contracts/provisioning.md Rules 1 and 2, FR-031): the plan is computed without writing.</summary>
public sealed class ProvisioningPlanTests
{
    private readonly ProjectFixture f = new();

    /// <summary>The inventory in the contract's order.</summary>
    public static readonly (string Id, string Target)[] Inventory =
    [
        ("P8", ".claude"), ("P8", ".claude/agents"), ("P8", ".agents"), ("P8", ".agents/skills"), ("P8", ".agents/skills/picard-orchestration"), ("P8", "docs"), ("P8", ".marstown"), ("P8", ".marstown/docs"), ("P8", ".marstown/tools"),
        ("P1", ".claude/agents/picard.md"), ("P2", "docs/Characters.md"), ("P3", ".marstown/docs/Agent_Project.md"),
        ("P4", ".marstown/docs/colony-report-template.md"), ("P5", ".marstown/tools/marstown.ps1"), ("P6", ".marstown/tools/log-quota.ps1"),
        ("P12", ".marstown/tools/marstown-hook.ps1"), ("P13", ".claude/settings.local.json"),
        ("P14", ".agents/skills/picard-orchestration/SKILL.md"), ("P15", "GEMINI.md"),
        ("P16", ".claude/agents/floyd.md"), ("P17", ".claude/agents/carol.md"), ("P18", ".claude/agents/scrooge.md"),
        ("P19", ".claude/agents/hodor.md"), ("P20", ".claude/agents/xavier.md"), ("P21", ".claude/agents/wright.md"),
        ("P22", "docs/Agent_Workplaces.md"), ("P23", "docs/Quality_CSharp.md"), ("P24", "docs/Agent_Standard.md"),
        ("P7", ".gitignore"), ("P11", ".marstown/manifest.json"),
    ];

    [Fact]
    public void An_empty_repository_has_every_item_missing_and_nothing_is_written()
    {
        var plan = f.Plan();

        Assert.Equal([.. Inventory.Select(i => i.Id), "P9"], plan.Items.Select(i => i.Id));
        Assert.Equal([.. Inventory.Select(i => i.Target), ProjectFixture.Project + @"\.git\marstown\colony.db"], plan.Items.Select(i => i.Target));
        Assert.All(plan.Items.Where(i => i.Id != "P7"), i => Assert.Equal(ItemState.Missing, i.State));
        Assert.Equal(
            ["add to .gitignore: dev_tools/"],
            plan.Items.Where(i => i.Id == "P7").Select(i => i.State == ItemState.NeedsManual ? i.Detail : "not needs-manual"));
        Assert.False(plan.NothingToDo);
        Assert.DoesNotContain(f.Fs.Log, e => e.Op is not ("length" or "read"));
    }

    [Fact]
    public void Each_item_that_is_present_is_Present()
    {
        f.Fs.AddFile(ProjectFixture.P(".claude/agents/picard.md"), "our own Picard");
        f.Fs.AddFile(ProjectFixture.P("docs/Characters.md"), "our own characters");

        var plan = f.Plan();

        Assert.Equal(
            [("P8", ".claude", ItemState.Present), ("P8", ".claude/agents", ItemState.Present), ("P8", "docs", ItemState.Present),
             ("P1", ".claude/agents/picard.md", ItemState.Present), ("P2", "docs/Characters.md", ItemState.Present)],
            plan.Items.Where(i => i.State == ItemState.Present).Select(i => (i.Id, i.Target, i.State)));
        Assert.All(plan.Items.Where(i => i.State == ItemState.Present), i => Assert.Equal("exists", i.Detail));
        Assert.Equal("would-skip P1 .claude/agents/picard.md exists", plan.Items.Single(i => i.Id == "P1").Line(plan: true));
    }

    [Theory]
    [InlineData("dev_tools/\n.marstown/\n")]
    [InlineData("# tools\r\ndev_tools\r\n/.marstown/\r\n")]
    [InlineData("/dev_tools/\n.marstown\n")]
    public void With_everything_present_and_ignored_there_is_nothing_to_do(string gitignore)
    {
        f.Apply();
        f.Fs.AddFile(ProjectFixture.P(".gitignore"), gitignore);

        var plan = f.Plan();

        Assert.True(plan.NothingToDo);
        Assert.All(plan.Items, i => Assert.Equal(ItemState.Present, i.State));
        Assert.Equal(["ignored"], plan.Items.Where(i => i.Id == "P7").Select(i => i.Detail));
    }

    [Theory]
    [InlineData("", "add to .gitignore: dev_tools/")]
    [InlineData("# dev_tools/\ndev_tools/quota.csv\n", "add to .gitignore: dev_tools/")]
    [InlineData("dev_tools\n", null)]
    [InlineData(".marstown/\n", "add to .gitignore: dev_tools/")]
    public void Only_a_missing_dev_tools_ignore_line_needs_a_manual_step(string gitignore, string? devTools)
    {
        f.Fs.AddFile(ProjectFixture.P(".gitignore"), gitignore);

        var checks = f.Plan().Items.Where(i => i.Id == "P7").ToList();

        Assert.Equal([devTools], checks.Select(i => i.State == ItemState.NeedsManual ? i.Detail : null));
    }

    [Fact]
    public void A_project_that_does_not_ignore_marstown_gets_no_manual_step_for_it()
    {
        f.Fs.AddFile(ProjectFixture.P(".gitignore"), "dev_tools/\n");

        var plan = f.Plan();

        Assert.DoesNotContain(plan.Items, i => i.Detail?.Contains(".marstown", StringComparison.Ordinal) == true);
        Assert.DoesNotContain(plan.Items, i => i.State == ItemState.NeedsManual);
    }

    [Fact]
    public void A_gitignore_with_a_utf8_bom_still_recognizes_dev_tools()
    {
        byte[] content = [0xEF, 0xBB, 0xBF, .. System.Text.Encoding.UTF8.GetBytes("dev_tools/\n")];
        f.Fs.AddFile(ProjectFixture.P(".gitignore"), content);

        var check = f.Plan().Items.Single(i => i.Id == "P7");

        Assert.Equal(ItemState.Present, check.State);
        Assert.Equal("ignored", check.Detail);
    }

    [Fact]
    public void A_database_at_an_older_schema_is_something_to_do()
    {
        f.Apply();
        f.Fs.AddFile(ProjectFixture.P(".gitignore"), "dev_tools/\n.marstown/\n");
        f.Store.State = DatabaseSchema.Older;

        var plan = f.Plan();

        Assert.False(plan.NothingToDo);
        var store = plan.Items.Single(i => i.Id == "P9");
        Assert.Equal(ItemState.Outdated, store.State);
        Assert.StartsWith("would-skip P9 ", store.Line(plan: true), StringComparison.Ordinal);
    }

    [Fact]
    public void A_folder_that_is_not_a_repository_is_not_usable()
    {
        f.Probe.Repository = null;

        var error = Assert.Throws<ProjectNotUsableException>(f.Plan);

        Assert.Contains("not a git repository", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_folder_inside_a_repository_is_not_usable()
    {
        f.Probe.Repository = new RepositoryInfo(@"C:\GitProjects\.git", @"C:\GitProjects", "main");

        var error = Assert.Throws<ProjectNotUsableException>(f.Plan);

        Assert.Contains("top folder", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_repository_without_specs_is_not_usable()
    {
        var bare = new ProjectFixture();
        bare.Fs.DeleteFile(ProjectFixture.P("specs/001-a/spec.md"));
        bare.Fs.DeleteEmptyDirectory(ProjectFixture.P("specs/001-a"));
        bare.Fs.DeleteEmptyDirectory(ProjectFixture.P("specs"));

        var error = Assert.Throws<ProjectNotUsableException>(bare.Plan);

        Assert.Contains("no specs", error.Message, StringComparison.Ordinal);
    }
}
