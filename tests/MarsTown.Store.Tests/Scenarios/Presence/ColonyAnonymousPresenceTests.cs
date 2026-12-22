using System.Text.Json.Nodes;
using MarsTown.Colony;
using MarsTown.Colony.Sources;
using MarsTown.Presence;

namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>017 T011: anonymous agents reach the colony JSON as the top-level <c>anonymous_presence</c> (contracts/).</summary>
public sealed class ColonyAnonymousPresenceTests : IDisposable
{
    private readonly PresenceScenario s = new();

    public ColonyAnonymousPresenceTests()
    {
        Write("specs/004-map-ui-shell/spec.md", "# Feature Specification: Map\n\n**Status**: Planned\n");
        Write(".claude/agents/hodor.md", "---\nname: hodor\n---\n\nHodor.\n");
        Write("docs/Agent_Workplaces.md", "# Agent workplaces\n\n- hodor: construction-site\n");
    }

    public void Dispose() => s.Dispose();

    private string Folder => s.Script.Repo.MainPath;

    private void Write(string path, string text)
    {
        var full = Path.Combine(Folder, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, text);
    }

    private JsonObject Colony()
    {
        var store = s.Script.Store("main");
        return JsonNode.Parse(ColonyJson.Write(ColonyOpener.Open(Folder, new StoreReader(store), [new PresenceContributor(store, s.Clock)])))!.AsObject();
    }

    [Fact]
    public void With_no_anonymous_agent_the_field_is_absent()
    {
        s.Report("main", "Hodor", feature: "004");
        Assert.False(Colony().ContainsKey("anonymous_presence"));
    }

    [Fact]
    public void An_unnamed_agent_on_a_file_is_written_with_anonymous_name_and_file()
    {
        s.Report("main", "general-purpose", detailJson: """{"file":"src/A.cs","agent_id":"a1"}""");
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        var colony = Colony();
        var row = Assert.Single(colony["anonymous_presence"]!.AsArray())!;
        Assert.True((bool)row["anonymous"]!);
        Assert.Equal("general-purpose", (string?)row["name"]);
        Assert.Equal("general-purpose", (string?)row["label"]);
        Assert.Equal("farm", (string?)row["place"]);
        Assert.Equal("src/A.cs", (string?)row["file"]);
        Assert.Equal("working", (string?)row["state"]);
        Assert.False((bool)row["at_house"]!);
        Assert.Equal("a1", (string?)row["agent_id"]);
        Assert.DoesNotContain(colony["agents"]!.AsArray(), a => a!["presence"] is JsonArray rows && rows.Any(r => r!["anonymous"] is not null));
    }

    [Fact]
    public void An_unnamed_agent_on_a_feature_stands_at_its_building_with_no_file()
    {
        s.Report("main", "explore", feature: "004");
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        var row = Assert.Single(Colony()["anonymous_presence"]!.AsArray())!;
        Assert.Equal("construction-site:004-map-ui-shell", (string?)row["place"]);
        Assert.True((bool)row["inside_building"]!);
        Assert.False(row.AsObject().ContainsKey("file"));
    }

    [Fact]
    public void The_state_is_never_sleeping_and_after_done_and_the_walk_the_field_is_gone()
    {
        s.Report("main", "explore", feature: "004");
        s.Clock.Advance(TimeSpan.FromMinutes(1));
        s.Report("main", "explore", kind: "done");
        s.Clock.Advance(TimeSpan.FromSeconds(5));

        var row = Assert.Single(Colony()["anonymous_presence"]!.AsArray())!;
        Assert.Equal("walking", (string?)row["state"]);
        Assert.Equal("colony-center", (string?)row["walk"]!["to"]);

        s.Clock.Advance(TimeSpan.FromSeconds(5));
        Assert.False(Colony().ContainsKey("anonymous_presence"));
    }
}
