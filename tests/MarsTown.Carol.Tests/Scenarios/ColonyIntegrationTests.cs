using System.Text.Json.Nodes;
using MarsTown.Carol.Tests.Doubles;
using MarsTown.Colony;
using MarsTown.Colony.Sources;
using MarsTown.Desk;
using MarsTown.Desk.Beacons;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Carol.Tests.Scenarios;

/// <summary>T033: the trash fields, trash_pile and the carol-list beacon appear in 003's colony JSON through the hooks.</summary>
public sealed class ColonyIntegrationTests : IDisposable
{
    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();
    private readonly CarolDouble carol;

    public ColonyIntegrationTests()
    {
        carol = new CarolDouble(repo, clock);
        Directory.CreateDirectory(Path.Combine(repo.MainPath, "specs", "001-a"));
        File.WriteAllText(Path.Combine(repo.MainPath, "specs", "001-a", "spec.md"), "# Feature Specification: A\n\n**Status**: Draft\n");
        repo.AddWorktree("stale", "stale-b");
        FixtureRepo.Git(repo.MainPath, "branch", "old-x");
    }

    public void Dispose() => repo.Dispose();

    [Fact]
    public void Before_a_list_the_colony_trash_carries_this_features_keys_and_the_pile_and_no_beacon()
    {
        var colony = Colony();

        JsonAssert.Equal(
            """
            [{"kind":"branch","name":"old-x","reason":"merged","branch":null,"class":"not_yet_listed","class_reason":"","overridden":false,"will_not_sweep":false},
             {"kind":"worktree","name":"stale","reason":"merged","branch":"stale-b","class":"not_yet_listed","class_reason":"","overridden":false,"will_not_sweep":false}]
            """,
            colony["trash"]);
        JsonAssert.Equal("""{"count":2,"pile_size":2,"cap":12,"list_state":"none"}""", colony["trash_pile"]);
        Assert.DoesNotContain(colony["desk"]!["beacons"]!.AsArray(), b => (string)b!["kind"]! == "carol-list");
    }

    [Fact]
    public void A_list_awaiting_approval_puts_the_carol_list_beacon_at_the_colony_center()
    {
        var listId = carol.MakeList();
        var madeAt = carol.Store.History(new HistoryFilter { Agent = CarolEvents.Carol }).Rows.Single()["recorded_at"]!.GetValue<string>();

        var colony = Colony();

        var beacon = colony["desk"]!["beacons"]!.AsArray().Single(b => (string)b!["kind"]! == "carol-list");
        JsonAssert.Equal(
            $$"""
            {"kind":"carol-list","label":"Carol's list","count":2,"items":[
              {"ref":"{{listId}}:worktree:stale","subject":"stale","raised_by":"Carol","raised_at":"{{madeAt}}","deferred":false,"text":"merged, clean","note":null},
              {"ref":"{{listId}}:branch:old-x","subject":"old-x","raised_by":"Carol","raised_at":"{{madeAt}}","deferred":false,"text":"merged, clean","note":null}],
             "place":"colony-center","state":"awaiting_approval","remove_count":2,"waiting_for":[],"approvable":true,"rest_rule_overrides":[]}
            """,
            beacon);
        Assert.Contains(colony["places"]!.AsArray(), p => (string)p!["id"]! == "colony-center");
        Assert.Equal("remove", colony["trash"]![0]!["class"]!.GetValue<string>());
    }

    private JsonObject Colony()
    {
        var store = carol.Store;
        var registry = DeskBeacons.Default();
        registry.Register(new CarolBeaconKind(clock));
        var model = ColonyOpener.Open(repo.MainPath, new StoreReader(store), [new CarolContributor(repo.MainPath, store, clock), new DeskContributor(registry, repo.MainPath, store)]);
        return JsonNode.Parse(ColonyJson.Write(model))!.AsObject();
    }
}
