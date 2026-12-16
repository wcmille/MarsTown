using System.Text.Json.Nodes;
using MarsTown.Colony;
using MarsTown.Colony.Contributors;
using MarsTown.Colony.Sources;
using MarsTown.Presence;

namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>
/// Task T028 (research P5): presence reaches 003's colony JSON through its contributor hook, as
/// <c>agents[].presence</c> and <c>presence_at</c>, using 003's agents and places (contracts/presence-library.md).
/// </summary>
public sealed class ColonyPresenceTests : IDisposable
{
    private readonly PresenceScenario s = new();

    public ColonyPresenceTests()
    {
        Write("specs/004-map-ui-shell/spec.md", "# Feature Specification: Map\n\n**Status**: Planned\n");
        Write(".claude/agents/hodor.md", "---\nname: hodor\n---\n\nHodor.\n");
        Write(".claude/agents/picard.md", "---\nname: picard\n---\n\nPicard.\n");
        Write(".claude/agents/wright.md", "---\nname: wright\n---\n\nWright.\n");
        Write("docs/Agent_Workplaces.md", "# Agent workplaces\n\n- hodor: construction-site\n- picard: colony-center\n- wright: farm\n");
    }

    public void Dispose() => s.Dispose();

    private string Folder => s.Script.Repo.MainPath;

    private void Write(string path, string text)
    {
        var full = Path.Combine(Folder, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, text);
    }

    private ColonyStore Store => s.Script.Store("main");

    private JsonObject Colony(PresenceContributor? contributor = null) =>
        JsonNode.Parse(ColonyJson.Write(ColonyOpener.Open(Folder, new StoreReader(Store), contributor is null ? null : [contributor])))!.AsObject();

    private static JsonNode? Agent(JsonObject colony, string name) =>
        colony["agents"]!.AsArray().Single(a => (string?)a!["name"] == name);

    [Fact]
    public void Each_agent_gets_its_presence_rows_and_the_colony_gets_the_snapshot_time()
    {
        s.Report("main", "Hodor", feature: "004");
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        var colony = Colony(new PresenceContributor(Store, s.Clock));

        Assert.Equal("2026-12-16T10:01:00.000Z", (string?)colony["presence_at"]);
        var hodor = Assert.Single(Agent(colony, "Hodor")!["presence"]!.AsArray())!;
        Assert.Equal("working", (string?)hodor["state"]);
        Assert.Equal("welding", (string?)hodor["animation"]);
        Assert.Equal("construction-site:004-map-ui-shell", (string?)hodor["place"]);
        Assert.True((bool)hodor["inside_building"]!);
        var picard = Assert.Single(Agent(colony, "Picard")!["presence"]!.AsArray())!;
        Assert.Equal("colony-center", (string?)picard["place"]);
        Assert.Equal("working", (string?)picard["state"]);
    }

    [Fact]
    public void A_sleeping_agent_walks_home_to_the_house_003_gives_it()
    {
        s.Report("main", "Hodor", feature: "004-map-ui-shell");
        s.Clock.Advance(TimeSpan.FromMinutes(30));

        var hodor = Agent(Colony(new PresenceContributor(Store, s.Clock)), "Hodor")!["presence"]![0]!;

        Assert.Equal("walking", (string?)hodor["state"]);
        Assert.Equal("house:hodor", (string?)hodor["walk"]!["to"]);
        Assert.Equal("house:hodor", (string?)Agent(Colony(), "Hodor")!["house"]);
    }

    [Fact]
    public void A_registry_place_type_is_a_place_named_by_its_type_as_003_names_it()
    {
        s.Report("main", "Wright", kind: "progress", placeType: "farm");
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        var colony = Colony(new PresenceContributor(Store, s.Clock));

        Assert.Equal("farm", (string?)Agent(colony, "Wright")!["presence"]![0]!["place"]);
        Assert.Equal("farm", (string?)Agent(colony, "Wright")!["place"]);
    }

    [Fact]
    public void At_expiry_an_agent_walks_home_from_a_registry_place_even_though_003_has_moved_it_home()
    {
        s.Report("main", "Wright", kind: "progress", placeType: "farm");
        s.Clock.Advance(TimeSpan.FromMinutes(30));

        var colony = Colony(new PresenceContributor(Store, s.Clock));

        Assert.Equal("house:wright", (string?)Agent(colony, "Wright")!["place"]);
        var wright = Agent(colony, "Wright")!["presence"]![0]!;
        Assert.Equal("walking", (string?)wright["state"]);
        Assert.Equal("farm", (string?)wright["walk"]!["from"]);
    }

    [Fact]
    public void A_place_type_outside_the_registry_leaves_the_agent_at_its_house_with_a_note()
    {
        Write("docs/Agent_Workplaces.md", "# Agent workplaces\n\n- hodor: construction-site\n- picard: colony-center\n- wright: moon-base\n");
        s.Report("main", "Wright", kind: "progress");
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        var wright = Agent(Colony(new PresenceContributor(Store, s.Clock)), "Wright")!["presence"]![0]!;

        Assert.Null((string?)wright["place"]);
        Assert.Equal("workplace type not on the map yet: moon-base", (string?)wright["note"]);
    }

    [Fact]
    public void A_feature_with_no_spec_gets_the_generic_spot_and_an_agent_with_no_definition_gets_no_presence()
    {
        s.Report("main", "Hodor", feature: "099-no-spec");
        s.Report("main", "Stranger", feature: "004");
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        var colony = Colony(new PresenceContributor(Store, s.Clock));

        var hodor = Agent(colony, "Hodor")!["presence"]![0]!;
        Assert.Equal("construction-site:099-no-spec", (string?)hodor["place"]);
        Assert.Equal("no spec for 099-no-spec", (string?)hodor["note"]);
        Assert.All(colony["agents"]!.AsArray().Where(a => (string?)a!["name"] == "Stranger"), a => Assert.Null(a!["presence"]));
    }

    [Fact]
    public void The_contributor_keeps_the_snapshot_it_wrote_for_the_ticker()
    {
        s.Report("main", "Hodor", feature: "004");
        s.Clock.Advance(TimeSpan.FromMinutes(1));
        var contributor = new PresenceContributor(Store, s.Clock);

        var colony = Colony(contributor);

        var snapshot = Assert.IsType<PresenceSnapshot>(contributor.LastSnapshot);
        Assert.Equal(s.Clock.UtcNow, snapshot.At);
        Assert.Equal(
            Agent(colony, "Hodor")!["presence"]![0]!.ToJsonString(),
            snapshot.Rows.Single(r => r.Agent == "Hodor").ToJson().ToJsonString());
    }

    [Fact]
    public void Without_the_contributor_the_colony_json_has_no_presence()
    {
        s.Report("main", "Hodor", feature: "004");

        var colony = Colony();

        Assert.Null(colony["presence_at"]);
        Assert.Null(Agent(colony, "Hodor")!["presence"]);
        Assert.IsAssignableFrom<IColonyContributor>(new PresenceContributor(Store, s.Clock));
    }
}
