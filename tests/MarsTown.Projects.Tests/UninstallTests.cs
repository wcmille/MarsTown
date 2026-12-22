using MarsTown.Projects.Provisioning;
using MarsTown.Projects.Tests.Harness;
using MarsTown.Store;

namespace MarsTown.Projects.Tests;

/// <summary>T026c (US7 sc.1 to sc.5, FR-029, SC-010, D17): uninstall removes only unedited manifest items.</summary>
public sealed class UninstallTests
{
    private readonly ProjectFixture f = new();

    private UninstallReport Uninstall(bool removeStore = false, bool confirmed = false) =>
        f.Provisioner.Uninstall(f.Provisioner.PlanUninstall(ProjectFixture.Project, f.Fs, f.Probe), f.Fs, removeStore, confirmed, f.Store);

    [Fact]
    public void With_no_edits_the_tree_is_as_before_and_the_database_is_kept()
    {
        f.Fs.AddFile(ProjectFixture.P("docs/Characters.md"), "ours");
        var before = f.Snapshot();
        f.Apply();

        var report = Uninstall();

        Assert.True(report.Ok);
        ProjectFixture.AssertSameTree(before, f.Snapshot());
        Assert.Equal(DatabaseSchema.Current, f.Store.State);
        Assert.False(report.StoreRemoved);
    }

    [Fact]
    public void An_edited_item_is_kept_and_reported_and_the_rest_removed()
    {
        f.Apply();
        f.Fs.AddFile(ProjectFixture.P(".claude/agents/picard.md"), "edited by the developer");

        var report = Uninstall();

        Assert.False(report.Ok);
        Assert.Equal("edited by the developer", f.Fs.Text(ProjectFixture.P(".claude/agents/picard.md")));
        Assert.Equal(UninstallAction.KeepEdited, report.Items.Single(i => i.Path == ".claude/agents/picard.md").Action);
        Assert.Equal(UninstallAction.KeepNotEmpty, report.Items.Single(i => i.Path == ".claude/agents").Action);
        Assert.False(f.Fs.FileExists(ProjectFixture.P(".marstown/tools/marstown.ps1")));
        Assert.False(f.Fs.DirectoryExists(ProjectFixture.P(".marstown")));
    }

    [Fact]
    public void A_missing_item_is_reported()
    {
        f.Apply();
        f.Fs.DeleteFile(ProjectFixture.P("docs/Characters.md"));

        var report = Uninstall();

        Assert.Equal(UninstallAction.KeepMissing, report.Items.Single(i => i.Path == "docs/Characters.md").Action);
        Assert.False(f.Fs.DirectoryExists(ProjectFixture.P("docs")));
    }

    [Fact]
    public void The_store_is_removed_only_with_remove_store_and_the_confirmation()
    {
        f.Apply();

        Uninstall(removeStore: true, confirmed: false);
        Assert.DoesNotContain("delete", f.Store.Calls);

        f.Apply();
        var report = Uninstall(removeStore: true, confirmed: true);
        Assert.Contains("delete", f.Store.Calls);
        Assert.True(report.StoreRemoved);
        Assert.Equal(DatabaseSchema.Missing, f.Store.State);
    }

    [Theory]
    [InlineData(null, "no MarsTown manifest")]
    [InlineData("""{ "version": 2, "items": [] }""", "newer")]
    [InlineData("not json", "cannot be read")]
    public void No_manifest_or_one_it_cannot_trust_deletes_nothing(string? manifest, string reason)
    {
        f.Apply();
        if (manifest is null)
        {
            f.Fs.DeleteFile(ProjectFixture.P(".marstown/manifest.json"));
        }
        else
        {
            f.Fs.AddFile(ProjectFixture.P(".marstown/manifest.json"), manifest);
        }

        var before = f.Snapshot();
        f.Fs.Log.Clear();

        var report = Uninstall(removeStore: true, confirmed: true);

        Assert.False(report.Ok);
        Assert.Contains(reason, report.Message, StringComparison.Ordinal);
        ProjectFixture.AssertSameTree(before, f.Snapshot());
        Assert.DoesNotContain(f.Fs.Log, e => e.Op is "delete" or "rmdir");
        Assert.DoesNotContain("delete", f.Store.Calls);
    }

    [Fact]
    public void A_file_that_existed_before_and_decoys_next_to_each_item_survive()
    {
        f.Fs.AddFile(ProjectFixture.P(".claude/agents/picard.md"), "ours");
        f.Apply();
        var decoys = new[] { "docs/notes.md", ".marstown/tools/mine.ps1", ".marstown/docs/mine.md", ".marstown/mine.json" };
        foreach (var decoy in decoys)
        {
            f.Fs.AddFile(ProjectFixture.P(decoy), "decoy");
        }

        Uninstall();

        Assert.Equal("ours", f.Fs.Text(ProjectFixture.P(".claude/agents/picard.md")));
        Assert.All(decoys, d => Assert.Equal("decoy", f.Fs.Text(ProjectFixture.P(d))));
        Assert.False(f.Fs.FileExists(ProjectFixture.P(".marstown/manifest.json")));
        Assert.False(f.Fs.FileExists(ProjectFixture.P("docs/Characters.md")));
    }

    [Fact]
    public void A_manifest_path_outside_the_project_is_never_deleted()
    {
        f.Apply();
        f.Fs.AddFile(@"C:\GitProjects\Other\x.txt", "x");
        var sha = Templates.Sha256("x"u8.ToArray());
        f.Fs.AddFile(ProjectFixture.P(".marstown/manifest.json"),
            $$"""{ "version": 1, "items": [ { "id": "P1", "path": "../Other/x.txt", "mode": "Create", "sha256": "{{sha}}", "size": 1 } ] }""");

        var report = Uninstall();

        Assert.True(f.Fs.FileExists(@"C:\GitProjects\Other\x.txt"));
        Assert.False(report.Ok);
        Assert.Contains("cannot be read", report.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_failed_file_delete_keeps_the_manifest_and_does_not_report_the_file_as_removed()
    {
        f.Apply();
        f.Fs.FailWhen = (op, p) => op == "delete" && p.EndsWith("log-quota.ps1", StringComparison.OrdinalIgnoreCase);

        var report = Uninstall();

        Assert.False(report.Ok);
        Assert.True(f.Fs.FileExists(ProjectFixture.P(".marstown/manifest.json")));
        Assert.Contains(ProjectFixture.P(".marstown/tools/log-quota.ps1"), report.LeftBehind);
        Assert.DoesNotContain(report.Items, i => i.Path == ".marstown/tools/log-quota.ps1" && i.Action == UninstallAction.Remove);
    }

    [Fact]
    public void A_missing_folder_remains_KeepMissing_after_uninstall()
    {
        f.Apply();
        f.Fs.DeleteFile(ProjectFixture.P("docs/Characters.md"));
        f.Fs.DeleteFile(ProjectFixture.P("docs/Agent_Workplaces.md"));
        f.Fs.DeleteFile(ProjectFixture.P("docs/Quality_CSharp.md"));
        f.Fs.DeleteFile(ProjectFixture.P("docs/Agent_Standard.md"));
        f.Fs.DeleteEmptyDirectory(ProjectFixture.P("docs"));

        var report = Uninstall();

        Assert.Equal(UninstallAction.KeepMissing, report.Items.Single(i => i.Path == "docs").Action);
    }
}
