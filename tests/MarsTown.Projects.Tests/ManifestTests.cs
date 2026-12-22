using System.Text.Json.Nodes;
using MarsTown.Projects.Provisioning;
using MarsTown.Projects.Tests.Harness;

namespace MarsTown.Projects.Tests;

/// <summary>T026b (US7 sc.1, FR-028, D16): <c>.marstown/manifest.json</c> lists exactly what the run created.</summary>
public sealed class ManifestTests
{
    private readonly ProjectFixture f = new();

    private JsonObject Manifest() => JsonNode.Parse(f.Fs.Text(ProjectFixture.P(".marstown/manifest.json")))!.AsObject();

    private static IEnumerable<(string Id, string Path, string Mode)> Entries(JsonObject manifest) =>
        manifest["items"]!.AsArray().Select(i => (i!["id"]!.GetValue<string>(), i["path"]!.GetValue<string>(), i["mode"]!.GetValue<string>()));

    [Fact]
    public void After_an_empty_repository_the_manifest_lists_every_created_item_with_its_hash_and_size()
    {
        f.Apply();

        var manifest = Manifest();
        Assert.Equal(1, manifest["version"]!.GetValue<int>());
        Assert.Equal(
            [("P8", ".claude", "Folder"), ("P8", ".claude/agents", "Folder"), ("P8", ".agents", "Folder"), ("P8", ".agents/skills", "Folder"),
             ("P8", ".agents/skills/picard-orchestration", "Folder"), ("P8", "docs", "Folder"), ("P8", ".marstown", "Folder"),
             ("P8", ".marstown/docs", "Folder"), ("P8", ".marstown/tools", "Folder"),
             ("P1", ".claude/agents/picard.md", "Create"), ("P2", "docs/Characters.md", "Create"), ("P3", ".marstown/docs/Agent_Project.md", "Create"),
             ("P4", ".marstown/docs/colony-report-template.md", "Create"), ("P5", ".marstown/tools/marstown.ps1", "Create"),
             ("P6", ".marstown/tools/log-quota.ps1", "Create"), ("P12", ".marstown/tools/marstown-hook.ps1", "Create"), ("P13", ".claude/settings.local.json", "Create"),
             ("P14", ".agents/skills/picard-orchestration/SKILL.md", "Create"), ("P15", "GEMINI.md", "Create"),
             ("P16", ".claude/agents/floyd.md", "Create"), ("P17", ".claude/agents/carol.md", "Create"),
             ("P18", ".claude/agents/scrooge.md", "Create"), ("P19", ".claude/agents/hodor.md", "Create"),
             ("P20", ".claude/agents/xavier.md", "Create"), ("P21", ".claude/agents/wright.md", "Create"),
             ("P22", "docs/Agent_Workplaces.md", "Create"), ("P23", "docs/Quality_CSharp.md", "Create"),
             ("P24", "docs/Agent_Standard.md", "Create")],
            Entries(manifest));
        Assert.All(manifest["items"]!.AsArray().Where(i => i!["mode"]!.GetValue<string>() == "Create"), item =>
        {
            var bytes = f.Fs.ReadAllBytesQuietly(ProjectFixture.P(item!["path"]!.GetValue<string>()));
            Assert.Equal(Templates.Sha256(bytes), item["sha256"]!.GetValue<string>());
            Assert.Equal(bytes.Length, item["size"]!.GetValue<int>());
            Assert.Matches("^[A-Za-z0-9_.-]+@[0-9a-f]{64}$", item["template"]!.GetValue<string>());
        });
    }

    [Fact]
    public void The_manifest_holds_no_machine_path()
    {
        f.Apply();

        var text = f.Fs.Text(ProjectFixture.P(".marstown/manifest.json"));
        Assert.DoesNotContain(@":\", text, StringComparison.Ordinal);
        Assert.DoesNotContain(@":\\", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Users", text, StringComparison.Ordinal);
    }

    [Fact]
    public void An_item_that_existed_before_is_not_listed()
    {
        f.Fs.AddFile(ProjectFixture.P(".claude/agents/picard.md"), "ours");

        f.Apply();

        Assert.DoesNotContain(Entries(Manifest()), e => e.Path is ".claude/agents/picard.md" or ".claude/agents" or ".claude");
    }

    [Fact]
    public void Existing_standard_agent_and_workplaces_are_not_listed_while_missing_ones_are_recorded()
    {
        f.Fs.AddFile(ProjectFixture.P(".claude/agents/floyd.md"), "our floyd");
        f.Fs.AddFile(ProjectFixture.P("docs/Agent_Workplaces.md"), "our workplaces");

        f.Apply();

        var entries = Entries(Manifest()).ToList();
        Assert.DoesNotContain(entries, e => e.Path is ".claude/agents/floyd.md" or "docs/Agent_Workplaces.md");
        Assert.Contains(("P17", ".claude/agents/carol.md", "Create"), entries);
        Assert.Contains(("P18", ".claude/agents/scrooge.md", "Create"), entries);
        Assert.Contains(("P19", ".claude/agents/hodor.md", "Create"), entries);
        Assert.Contains(("P20", ".claude/agents/xavier.md", "Create"), entries);
        Assert.Contains(("P21", ".claude/agents/wright.md", "Create"), entries);
    }

    [Fact]
    public void A_marstown_folder_without_a_manifest_gets_one_of_this_runs_items_only()
    {
        f.Fs.AddFile(ProjectFixture.P(".marstown/tools/marstown.ps1"), "someone's shim");

        f.Apply();

        var paths = Entries(Manifest()).Select(e => e.Path).ToList();
        Assert.DoesNotContain(".marstown/tools/marstown.ps1", paths);
        Assert.DoesNotContain(".marstown", paths);
        Assert.DoesNotContain(".marstown/tools", paths);
        Assert.Contains(".marstown/tools/log-quota.ps1", paths);
        Assert.Equal("someone's shim", f.Fs.Text(ProjectFixture.P(".marstown/tools/marstown.ps1")));
    }

    [Fact]
    public void A_later_run_that_creates_an_item_adds_it_to_the_manifest_and_keeps_the_rest()
    {
        f.Apply();
        var first = Entries(Manifest()).ToList();
        f.Fs.DeleteFile(ProjectFixture.P(".marstown/tools/log-quota.ps1"));

        var report = f.Apply();

        Assert.True(report.Ok);
        Assert.Equal(first, Entries(Manifest()));
        Assert.Equal("created", report.Items.Single(i => i.Id == "P6").Result);
        Assert.Equal("created", report.Items.Single(i => i.Id == "P11").Result);
    }

    [Fact]
    public void Nothing_is_written_to_the_projects_own_tools_folder()
    {
        f.Fs.AddDirectory(ProjectFixture.P("tools"));

        f.Apply();

        Assert.DoesNotContain(f.Fs.Log, e => e.Path.StartsWith(ProjectFixture.P("tools") + "\\", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("""{ "version": 1, "items": "not-an-array" }""")]
    [InlineData("""{ "version": 1, "items": {} }""")]
    public void Read_returns_null_when_items_is_present_and_not_an_array(string json)
    {
        var manifest = InstallManifest.Read(System.Text.Encoding.UTF8.GetBytes(json));

        Assert.Null(manifest);
    }
}
