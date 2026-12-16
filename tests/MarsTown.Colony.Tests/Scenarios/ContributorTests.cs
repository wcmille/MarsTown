using System.Text.Json.Nodes;
using MarsTown.Colony.Contributors;
using MarsTown.Colony.Model;
using MarsTown.Colony.Tests.Harness;

namespace MarsTown.Colony.Tests.Scenarios;

/// <summary>T046 (research R17, contracts/colony-json.md "Contributor slots"): later features add to the colony JSON.</summary>
public sealed class ContributorTests : IDisposable
{
    private readonly ColonyFixture fixture = new(git: true);

    public ContributorTests()
    {
        fixture.WriteFile("specs/001-a/spec.md", "# Feature Specification: A\n\n**Status**: Draft\n");
        fixture.WriteFile(".claude/agents/hodor.md", "---\nname: hodor\n---\n\nWorkplace: construction site\n");
        fixture.Commit("fixture");
        fixture.AddWorktree("gone", "gone-b");
        fixture.DeleteWorktreeFolder("gone");
    }

    public void Dispose() => fixture.Dispose();

    private sealed class Contributor(string name, Action<ColonyContext, ColonyExtensions> contribute) : IColonyContributor
    {
        public string Name => name;

        public List<ColonyContext> Seen { get; } = [];

        public void Contribute(ColonyContext context, ColonyExtensions extensions)
        {
            Seen.Add(context);
            contribute(context, extensions);
        }
    }

    private string Derive(params IColonyContributor[] contributors) =>
        ColonyJson.Write(ColonyOpener.Open(fixture.Folder, store: null, contributors));

    [Fact]
    public void With_no_contributor_the_json_is_byte_identical() =>
        Assert.Equal(ColonyJson.Write(ColonyOpener.Open(fixture.Folder, store: null)), Derive());

    [Fact]
    public void Contributions_appear_after_the_core_properties_in_registration_order()
    {
        var desk = new Contributor("desk", (_, x) =>
        {
            x.SetTopLevel("desk", new JsonObject { ["questions"] = 0 });
            x.SetAgentField("Hodor", "presence", "walking");
            x.SetPlaceField("colony-center", "findings", new JsonArray());
        });
        var trash = new Contributor("trash", (_, x) =>
        {
            x.SetTopLevel("trash_pile", 1);
            x.SetTrashField("worktree", "gone", "age_days", 3);
            x.SetAgentField("Hodor", "mood", "busy");
            x.AddObject(new MapObject("alien:1", "alien", "construction-site:001-a", "bug 1"));
        });

        var json = JsonNode.Parse(Derive(desk, trash))!.AsObject();

        Assert.Equal(
            ["model_version", "features", "agents", "places", "objects", "trash", "messages", "review_flags", "warnings", "desk", "trash_pile"],
            json.Select(p => p.Key));
        Assert.Equal(["name", "known", "house", "workplace_types", "place", "last_report", "presence", "mood"], json["agents"]![0]!.AsObject().Select(p => p.Key));
        Assert.Equal("[]", json["places"]!.AsArray().Single(p => p!["id"]!.GetValue<string>() == "colony-center")!["findings"]!.ToJsonString());
        Assert.Equal(3, json["trash"]![0]!["age_days"]!.GetValue<int>());
        Assert.Contains(json["objects"]!.AsArray(), o => o!["id"]!.GetValue<string>() == "alien:1" && o["kind"]!.GetValue<string>() == "alien");
        Assert.Equal("Hodor", Assert.Single(desk.Seen).Colony.Agents[0].Name);
    }

    [Fact]
    public void A_contributor_that_throws_adds_a_warning_and_nothing_else()
    {
        var failing = new Contributor("broken", (_, x) =>
        {
            x.SetTopLevel("half", 1);
            throw new InvalidOperationException("boom");
        });
        var without = JsonNode.Parse(Derive())!.AsObject();

        var json = JsonNode.Parse(Derive(failing))!.AsObject();

        Assert.False(json.ContainsKey("half"));
        Assert.Contains(json["warnings"]!.AsArray(), w => w!.ToJsonString() == """{"code":"contributor-failed","subject":"broken","message":"boom"}""");
        json["warnings"] = without["warnings"]!.DeepClone();
        Assert.Equal(without.ToJsonString(), json.ToJsonString());
    }

    [Fact]
    public void An_object_of_an_unregistered_kind_is_refused_with_a_warning()
    {
        var odd = new Contributor("odd", (_, x) => x.AddObject(new MapObject("ship:1", "spaceship", "data-core", "ship")));

        var json = JsonNode.Parse(Derive(odd))!.AsObject();

        Assert.DoesNotContain(json["objects"]!.AsArray(), o => o!["id"]!.GetValue<string>() == "ship:1");
        Assert.Contains(json["warnings"]!.AsArray(), w => w!["code"]!.GetValue<string>() == "contributor-failed"
            && w["subject"]!.GetValue<string>() == "odd" && w["message"]!.GetValue<string>() == "object kind 'spaceship' is not in the registry");
    }

    [Fact]
    public void A_contributor_cannot_replace_a_core_property()
    {
        var takeover = new Contributor("takeover", (_, x) => x.SetTopLevel("features", new JsonArray()));

        var json = JsonNode.Parse(Derive(takeover))!.AsObject();

        Assert.Single(json["features"]!.AsArray());
        Assert.Contains(json["warnings"]!.AsArray(), w => w!["code"]!.GetValue<string>() == "contributor-failed" && w["subject"]!.GetValue<string>() == "takeover");
    }
}
