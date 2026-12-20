using MarsTown.Projects.Provisioning;
using MarsTown.Projects.Tests.Harness;
using MarsTown.Store;

namespace MarsTown.Projects.Tests;

/// <summary>T025 (US5 sc.4, SC-004, FR-018, D13): a failure at any step removes what the run created and nothing else.</summary>
public sealed class ProvisioningRollbackTests
{
    private readonly ProjectFixture f = new();

    public ProvisioningRollbackTests()
    {
        f.Fs.AddFile(ProjectFixture.P("docs/Characters.md"), "ours");
        f.Fs.AddFile(ProjectFixture.P(".gitignore"), "bin/\n");
    }

    /// <summary>Each step's write: a folder, every new file and the manifest.</summary>
    public static TheoryData<string, string> Steps() => new()
    {
        { "mkdir", ProjectFixture.P(".claude") },
        { "mkdir", ProjectFixture.P(".agents/skills/picard-orchestration") },
        { "mkdir", ProjectFixture.P(".marstown/tools") },
        { "move", ProjectFixture.P(".claude/agents/picard.md") },
        { "write", ProjectFixture.P(".marstown/docs/Agent_Project.md.marstown-tmp") },
        { "move", ProjectFixture.P(".marstown/docs/colony-report-template.md") },
        { "move", ProjectFixture.P(".marstown/tools/marstown.ps1") },
        { "move", ProjectFixture.P(".marstown/tools/log-quota.ps1") },
        { "move", ProjectFixture.P(".agents/skills/picard-orchestration/SKILL.md") },
        { "move", ProjectFixture.P("GEMINI.md") },
        { "move", ProjectFixture.P(".claude/agents/floyd.md") },
        { "move", ProjectFixture.P(".claude/agents/carol.md") },
        { "move", ProjectFixture.P(".claude/agents/scrooge.md") },
        { "move", ProjectFixture.P(".claude/agents/hodor.md") },
        { "move", ProjectFixture.P(".claude/agents/xavier.md") },
        { "move", ProjectFixture.P(".claude/agents/wright.md") },
        { "move", ProjectFixture.P("docs/Agent_Workplaces.md") },
        { "move", ProjectFixture.P(".marstown/manifest.json") },
    };

    [Theory]
    [MemberData(nameof(Steps))]
    public void A_failure_at_a_step_leaves_the_tree_as_it_was(string op, string path)
    {
        var before = f.Snapshot();
        f.Fs.FailWhen = (o, p) => o == op && string.Equals(p, path, StringComparison.OrdinalIgnoreCase);

        var report = f.Apply();

        Assert.False(report.Ok);
        ProjectFixture.AssertSameTree(before, f.Snapshot());
        Assert.Empty(report.LeftBehind);
        var failed = report.Items.Single(i => i.State == ItemState.Failed
            && !i.Detail!.StartsWith("rolled back: ", StringComparison.Ordinal) && !i.Detail.StartsWith("not run: ", StringComparison.Ordinal));
        Assert.Contains("injected failure", failed.Detail, StringComparison.Ordinal);
        Assert.All(report.Items, i => Assert.Contains(i.Result, new[] { "failed", "skipped", "needs-manual" }));
        Assert.DoesNotContain("ensure", f.Store.Calls);
    }

    [Fact]
    public void A_store_failure_removes_the_files_and_the_database_this_run_created()
    {
        var before = f.Snapshot();
        f.Store.FailEnsure = true;

        var report = f.Apply();

        Assert.False(report.Ok);
        ProjectFixture.AssertSameTree(before, f.Snapshot());
        Assert.Equal(["ensure", "delete"], f.Store.Calls);
        Assert.Equal(DatabaseSchema.Missing, f.Store.State);
        var store = report.Items.Single(i => i.Id == "P9");
        Assert.Equal("failed", store.Result);
        Assert.Contains("locked", store.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void A_database_that_existed_before_is_never_deleted()
    {
        f.Store.State = DatabaseSchema.Older;
        f.Store.FailEnsure = true;

        f.Apply();

        Assert.Equal(["ensure"], f.Store.Calls);
    }

    [Fact]
    public void A_database_this_run_created_that_already_holds_events_is_kept()
    {
        f.Store.FailEnsure = true;
        f.Store.Events = true;

        var report = f.Apply();

        Assert.Equal(["ensure"], f.Store.Calls);
        Assert.Contains(report.LeftBehind, p => p.EndsWith("colony.db", StringComparison.Ordinal));
    }

    [Fact]
    public void A_rollback_that_fails_lists_what_it_left_behind()
    {
        f.Fs.FailWhen = (op, p) =>
            (op == "move" && p.EndsWith("marstown.ps1", StringComparison.OrdinalIgnoreCase))
            || (op == "delete" && p.EndsWith("picard.md", StringComparison.OrdinalIgnoreCase));

        var report = f.Apply();

        Assert.False(report.Ok);
        Assert.Equal([ProjectFixture.P(".claude/agents/picard.md"), ProjectFixture.P(".claude/agents"), ProjectFixture.P(".claude")], report.LeftBehind);
        Assert.True(f.Fs.FileExists(ProjectFixture.P(".claude/agents/picard.md")));
        Assert.False(f.Fs.FileExists(ProjectFixture.P(".marstown/docs/Agent_Project.md")));
    }

    [Fact]
    public void The_items_after_the_failure_are_not_run()
    {
        f.Fs.FailWhen = (op, p) => op == "move" && p.EndsWith("Agent_Project.md", StringComparison.OrdinalIgnoreCase);

        var report = f.Apply();

        var failed = report.Items.Where(i => i.State == ItemState.Failed).ToList();
        Assert.Equal("P3", failed.First(i => i.Detail!.StartsWith("injected", StringComparison.Ordinal)).Id);
        Assert.All(report.Items.SkipWhile(i => i.Id != "P3").Skip(1).Where(i => i.Id != "P7"), i => Assert.Equal("not run: P3 failed", i.Detail));
        Assert.Equal("rolled back: P3 failed", report.Items.Single(i => i.Id == "P1").Detail);
        Assert.Equal("skipped", report.Items.Single(i => i.Id == "P2").Result);
    }

    [Fact]
    public void A_newer_manifest_version_is_refused_and_left_untouched()
    {
        const string newer = """{ "version": 2, "items": [ { "id": "P1", "path": ".claude/agents/picard.md", "mode": "Create" } ] }""";
        f.Fs.AddFile(ProjectFixture.P(".marstown/manifest.json"), newer);
        var before = f.Snapshot();

        var report = f.Apply();

        Assert.False(report.Ok);
        Assert.Equal(newer, f.Fs.Text(ProjectFixture.P(".marstown/manifest.json")));
        ProjectFixture.AssertSameTree(before, f.Snapshot());
        Assert.Contains("newer", report.Items.Single(i => i.Id == "P11").Detail, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void A_failed_manifest_overwrite_does_not_restore_over_the_untouched_manifest()
    {
        f.Apply();
        f.Fs.DeleteFile(ProjectFixture.P(".marstown/tools/log-quota.ps1"));
        var manifestBefore = f.Fs.Text(ProjectFixture.P(".marstown/manifest.json"));
        f.Fs.Log.Clear();
        var failedOnce = false;
        f.Fs.FailWhen = (op, p) =>
        {
            if (!failedOnce && op == "write" && p.EndsWith(".marstown/manifest.json.marstown-tmp".Replace('/', '\\'), StringComparison.OrdinalIgnoreCase))
            {
                failedOnce = true;
                return true;
            }

            return false;
        };

        var report = f.Apply();

        Assert.False(report.Ok);
        Assert.Equal(manifestBefore, f.Fs.Text(ProjectFixture.P(".marstown/manifest.json")));
        Assert.Empty(report.LeftBehind);
        Assert.DoesNotContain(f.Fs.Log, e => e.Op == "move" && e.Path.EndsWith("manifest.json", StringComparison.OrdinalIgnoreCase));
    }
}
