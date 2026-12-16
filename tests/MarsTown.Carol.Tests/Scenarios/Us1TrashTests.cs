using System.Text.Json.Nodes;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Carol.Tests.Scenarios;

/// <summary>T010, US1: one pile, an exact count, items from git, the same from any worktree (contracts/trash-colony-json.md).</summary>
public sealed class Us1TrashTests : IDisposable
{
    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();

    public void Dispose() => repo.Dispose();

    [Fact]
    public void Sc1_only_main_gives_an_empty_trash_no_pile_and_no_beacon()
    {
        var section = Section(repo.MainPath);

        JsonAssert.Equal("""{"count":0,"pile_size":0,"cap":12,"list_state":"none"}""", section["trash_pile"]);
        Assert.Empty(section["trash"]!.AsArray());
        Assert.Null(TrashSection.Build(repo.MainPath, new ColonyStore(RepositoryLocator.Locate(repo.MainPath), clock), clock).Beacon);
    }

    [Fact]
    public void Sc2_two_merged_branches_and_one_stale_worktree_are_three_items_and_the_worktree_branch_counts_once()
    {
        repo.AddWorktree("stale", "stale-b");
        FixtureRepo.Git(repo.MainPath, "branch", "old-x");
        FixtureRepo.Git(repo.MainPath, "branch", "old-y");

        var section = Section(repo.MainPath);

        Assert.Equal(3, section["trash_pile"]!["count"]!.GetValue<int>());
        Assert.Equal(3, section["trash_pile"]!["pile_size"]!.GetValue<int>());
        Assert.Equal(["worktree stale stale-b", "branch old-x ", "branch old-y "], Items(section, i => $"{i["kind"]} {i["name"]} {i["branch"]}"));
    }

    [Fact]
    public void Sc3_the_section_is_the_same_from_the_main_checkout_and_from_another_worktree()
    {
        var other = repo.AddWorktree("stale", "stale-b");
        FixtureRepo.Git(repo.MainPath, "branch", "old-x");

        var fromMain = Section(repo.MainPath);
        var fromOther = Section(other);

        Assert.Equal(2, fromMain["trash_pile"]!["count"]!.GetValue<int>());
        JsonAssert.Equal(fromMain.ToJsonString(), fromOther);
    }

    [Theory]
    [InlineData(13)]
    [InlineData(20)]
    public void Sc5_above_the_cap_the_pile_stays_at_12_and_the_count_is_exact(int branches)
    {
        for (var i = 0; i < branches; i++)
        {
            FixtureRepo.Git(repo.MainPath, "branch", $"old-{i:D2}");
        }

        var pile = Section(repo.MainPath)["trash_pile"];

        JsonAssert.Equal($$"""{"count":{{branches}},"pile_size":12,"cap":12,"list_state":"none"}""", pile);
    }

    [Fact]
    public void Sc6_before_carol_lists_the_items_are_not_yet_listed_and_nothing_says_remove_keep_or_ask()
    {
        repo.AddWorktree("stale", "stale-b");
        FixtureRepo.Git(repo.MainPath, "branch", "old-x");

        var section = Section(repo.MainPath);

        Assert.Equal("none", section["trash_pile"]!["list_state"]!.GetValue<string>());
        Assert.Equal(["not_yet_listed", "not_yet_listed"], Items(section, i => i["class"]!.GetValue<string>()));
        var text = section.ToJsonString();
        Assert.DoesNotContain("\"remove\"", text, StringComparison.Ordinal);
        Assert.DoesNotContain("\"keep\"", text, StringComparison.Ordinal);
        Assert.DoesNotContain("\"ask\"", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Antigravity_worktrees_and_their_branches_are_left_out()
    {
        repo.AddWorktree(Path.Combine(".gemini", "antigravity", "ag1"), "ag-b");
        FixtureRepo.Git(repo.MainPath, "branch", "old-x");

        var section = Section(repo.MainPath);

        Assert.Equal(["branch old-x"], Items(section, i => $"{i["kind"]} {i["name"]}"));
    }

    [Fact]
    public void Trash_items_carry_003s_keys_first()
    {
        FixtureRepo.Git(repo.MainPath, "branch", "old-x");

        var item = Assert.Single(Section(repo.MainPath)["trash"]!.AsArray())!.AsObject();

        Assert.Equal(["kind", "name", "reason", "branch", "class", "class_reason", "overridden", "will_not_sweep"], item.Select(p => p.Key));
        Assert.Equal("merged", item["reason"]!.GetValue<string>());
    }

    private JsonObject Section(string from) =>
        TrashSection.Build(from, new ColonyStore(RepositoryLocator.Locate(from), clock), clock).ToJson();

    private static List<string> Items(JsonObject section, Func<JsonNode, string> line) =>
        [.. section["trash"]!.AsArray().Select(i => line(i!))];
}
