using System.Text.Json.Nodes;
using MarsTown.Projects.Provisioning;
using MarsTown.Projects.Tests.Harness;

namespace MarsTown.Projects.Tests;

/// <summary>
/// 016 T047 and T048 (FR-028, FR-031, FR-032, D18; developer: "We cannot replace a hook file"): P12 and P13 are
/// created only when absent; an existing hook script or settings file is never opened for writing, and an existing
/// settings file is never read: it gets <c>needs-manual</c> with the exact JSON to add.
/// </summary>
public sealed class HookProvisioningTests
{
    private const string HookPath = ".marstown/tools/marstown-hook.ps1";
    private const string SettingsPath = ".claude/settings.local.json";

    private readonly ProjectFixture f = new();

    [Fact]
    public void An_empty_repository_plans_and_gets_the_hook_script_and_the_settings_file_after_the_tools()
    {
        var plan = f.Plan();
        var ids = plan.Items.Select(i => i.Id).ToList();
        Assert.Equal(ids.IndexOf("P6") + 1, ids.IndexOf("P12"));
        Assert.Equal(ids.IndexOf("P12") + 1, ids.IndexOf("P13"));
        Assert.All(plan.Items.Where(i => i.Id is "P12" or "P13"), i => Assert.Equal(ItemState.Missing, i.State));

        var report = f.Apply();

        Assert.True(report.Ok);
        Assert.Equal(Templates.Bytes(Templates.Hook), f.Fs.ReadAllBytesQuietly(ProjectFixture.P(HookPath)));
        Assert.Equal(Templates.Bytes(Templates.HookSettings), f.Fs.ReadAllBytesQuietly(ProjectFixture.P(SettingsPath)));
        var manifest = JsonNode.Parse(f.Fs.Text(ProjectFixture.P(ProjectProvisioner.ManifestPath)))!["items"]!.AsArray();
        Assert.Contains(manifest, i => (string)i!["id"]! == "P12" && (string)i!["path"]! == HookPath);
        Assert.Contains(manifest, i => (string)i!["id"]! == "P13" && (string)i!["path"]! == SettingsPath);
    }

    [Fact]
    public void An_existing_settings_file_is_needs_manual_with_the_hooks_json_and_is_never_read_or_written()
    {
        f.Fs.AddFile(ProjectFixture.P(SettingsPath), "{ \"permissions\": { \"allow\": [] } }");
        var before = f.Fs.VersionOf(ProjectFixture.P(SettingsPath));

        var plan = f.Plan();
        var report = f.Apply();

        foreach (var item in new[] { plan.Items.Single(i => i.Id == "P13"), report.Items.Single(i => i.Id == "P13") })
        {
            Assert.Equal(ItemState.NeedsManual, item.State);
            Assert.StartsWith("merge into .claude/settings.local.json: ", item.Detail, StringComparison.Ordinal);
            var json = JsonNode.Parse(item.Detail!["merge into .claude/settings.local.json: ".Length..])!;
            Assert.Equal(JsonNode.Parse(Templates.Bytes(Templates.HookSettings))!.ToJsonString(), json.ToJsonString());
            Assert.DoesNotContain('\n', item.Detail);
        }

        Assert.Equal("needs-manual", report.Items.Single(i => i.Id == "P13").Result);
        Assert.Equal(before, f.Fs.VersionOf(ProjectFixture.P(SettingsPath)));
        Assert.DoesNotContain(f.Fs.Log, e => e.Path.EndsWith("settings.local.json", StringComparison.OrdinalIgnoreCase) && e.Op is not "exists");
        Assert.DoesNotContain(JsonNode.Parse(f.Fs.Text(ProjectFixture.P(ProjectProvisioner.ManifestPath)))!["items"]!.AsArray(), i => (string)i!["id"]! == "P13");
        Assert.True(report.Ok);
    }

    [Fact]
    public void An_existing_hook_script_is_kept_byte_for_byte_even_when_it_differs_from_the_template()
    {
        f.Fs.AddFile(ProjectFixture.P(HookPath), "# an older hook script\nexit 0\n");
        var before = f.Fs.VersionOf(ProjectFixture.P(HookPath));

        var report = f.Apply();

        Assert.Equal(("skipped", "exists"), (report.Items.Single(i => i.Id == "P12").Result, report.Items.Single(i => i.Id == "P12").Detail));
        Assert.Equal("# an older hook script\nexit 0\n", f.Fs.Text(ProjectFixture.P(HookPath)));
        Assert.Equal(before, f.Fs.VersionOf(ProjectFixture.P(HookPath)));
        Assert.DoesNotContain(f.Fs.Changed, p => p.EndsWith("marstown-hook.ps1", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void A_second_run_writes_nothing_and_the_check_view_names_both_files()
    {
        f.Apply();
        f.Fs.Log.Clear();

        var second = f.Apply();
        Assert.Empty(f.Fs.Changed);
        Assert.Equal(["skipped", "skipped"], second.Items.Where(i => i.Id is "P12" or "P13").Select(i => i.Result));

        var fresh = new ProjectFixture();
        var lines = fresh.Plan().Items.Select(i => i.Line(plan: true)).ToList();
        Assert.Contains("would-create P12 " + HookPath, lines);
        Assert.Contains("would-create P13 " + SettingsPath, lines);
    }

    [Fact]
    public void A_failure_writing_the_settings_file_rolls_back_the_hook_script_too()
    {
        f.Fs.FailWhen = (op, p) => op == "move" && p.EndsWith("settings.local.json", StringComparison.OrdinalIgnoreCase);

        var report = f.Apply();

        Assert.False(report.Ok);
        Assert.False(f.Fs.FileExists(ProjectFixture.P(HookPath)));
        Assert.False(f.Fs.FileExists(ProjectFixture.P(SettingsPath)));
        Assert.Equal("failed", report.Items.Single(i => i.Id == "P13").Result);
        Assert.Contains("injected failure", report.Items.Single(i => i.Id == "P13").Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void An_unreadable_manifest_does_not_throw_and_treats_existing_settings_as_needs_manual()
    {
        f.Fs.AddFile(ProjectFixture.P(SettingsPath), "{ \"permissions\": { \"allow\": [] } }");
        f.Fs.AddFile(ProjectFixture.P(ProjectProvisioner.ManifestPath), "{}");
        f.Fs.FailWhen = (op, p) => op == "read" && p.EndsWith("manifest.json", StringComparison.OrdinalIgnoreCase);

        var plan = f.Plan();

        Assert.Equal(ItemState.NeedsManual, plan.Items.Single(i => i.Id == "P13").State);
    }
}
