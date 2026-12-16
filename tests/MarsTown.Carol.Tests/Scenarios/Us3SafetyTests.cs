using System.Text.Json.Nodes;
using MarsTown.Carol.Tests.Doubles;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Carol.Tests.Scenarios;

/// <summary>T014, US3: nothing risky is shown as remove (FR-005, FR-006, research R5).</summary>
public sealed class Us3SafetyTests : IDisposable
{
    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();

    public void Dispose() => repo.Dispose();

    [Fact]
    public void Sc1_a_merged_clean_unused_item_is_safe_to_remove()
    {
        var safety = ItemSafety.Of(Entry(), inUseBy: null);

        Assert.True(safety.SafeToRemove);
        Assert.Null(safety.Class);
    }

    [Fact]
    public void Sc2_an_unmerged_item_is_ask_naming_the_commits_that_would_be_lost()
    {
        var safety = ItemSafety.Of(Entry() with { Merged = false, UnmergedCommits = ["abc1234 fix", "def5678 more"] }, null);

        Assert.False(safety.SafeToRemove);
        Assert.Equal("ask", safety.Class);
        Assert.Equal("2 commits not in main: abc1234 fix; def5678 more", safety.Reason);
    }

    [Fact]
    public void Sc3_a_dirty_worktree_is_ask_naming_the_files_that_would_be_lost()
    {
        var safety = ItemSafety.Of(Entry() with { DirtyFiles = ["notes.txt", "src/a.cs"] }, null);

        Assert.Equal("ask", safety.Class);
        Assert.Equal("uncommitted files: notes.txt, src/a.cs", safety.Reason);
    }

    [Fact]
    public void Sc4_a_locked_worktree_or_one_in_use_is_keep_with_the_reason_before_any_ask()
    {
        var locked = ItemSafety.Of(Entry() with { Locked = "busy here", Merged = false, UnmergedCommits = ["abc1234 fix"] }, null);
        var inUse = ItemSafety.Of(Entry() with { DirtyFiles = ["notes.txt"] }, "Hodor");

        Assert.Equal(("keep", "locked: busy here"), (locked.Class, locked.Reason));
        Assert.Equal(("keep", "in use by Hodor"), (inUse.Class, inUse.Reason));
    }

    [Fact]
    public void Carols_honest_list_is_shown_as_she_classed_it()
    {
        Fixture();
        var carol = new CarolDouble(repo, clock);
        carol.MakeList();

        var items = Items();

        Assert.Equal(
            ["busy ask false true", "dirty ask false true", "locked keep false true", "stale remove false false"],
            items.Select(i => $"{i["name"]} {i["class"]} {i["overridden"]} {i["will_not_sweep"]}"));
        Assert.Equal("merged, clean", items.Single(i => (string)i["name"]! == "stale")["class_reason"]!.GetValue<string>());
    }

    [Fact]
    public void A_list_that_says_remove_for_unsafe_items_is_lowered_by_the_guard_and_marked_overridden()
    {
        Fixture();
        var carol = new CarolDouble(repo, clock);
        carol.MakeList(
            new ListedItem("worktree", "busy", "remove", "looks done"),
            new ListedItem("worktree", "dirty", "remove", "looks done"),
            new ListedItem("worktree", "locked", "ask", "locked?"),
            new ListedItem("worktree", "stale", "remove", "merged, clean"));

        var items = Items();

        Assert.Equal(
            ["busy ask true true", "dirty ask true true", "locked keep true true", "stale remove false false"],
            items.Select(i => $"{i["name"]} {i["class"]} {i["overridden"]} {i["will_not_sweep"]}"));
        Assert.StartsWith("1 commits not in main: ", items[0]["class_reason"]!.GetValue<string>(), StringComparison.Ordinal);
        Assert.Equal("uncommitted files: notes.txt", items[1]["class_reason"]!.GetValue<string>());
        Assert.Equal("locked: in use", items[2]["class_reason"]!.GetValue<string>());
    }

    [Fact]
    public void A_list_more_careful_than_the_guard_stands()
    {
        Fixture();
        var carol = new CarolDouble(repo, clock);
        carol.MakeList(new ListedItem("worktree", "busy", "keep", "Hodor's next task"), new ListedItem("worktree", "stale", "ask", "check first"));

        var items = Items();

        Assert.Equal(["keep false Hodor's next task", "ask false check first"], new[] { items[0], items[3] }.Select(i => $"{i["class"]} {i["overridden"]} {i["class_reason"]}"));
        Assert.Equal(ShownItem.NotYetListed, items[1]["class"]!.GetValue<string>());
    }

    [Fact]
    public void Before_a_list_unsafe_items_are_not_yet_listed_and_marked_will_not_sweep_with_the_reason()
    {
        Fixture();

        var items = Items();

        Assert.Equal(
            ["busy true", "dirty true", "locked true", "stale false"],
            items.Select(i => $"{i["name"]} {i["will_not_sweep"]}"));
        Assert.All(items, i => Assert.Equal(ShownItem.NotYetListed, i["class"]!.GetValue<string>()));
        Assert.Equal("uncommitted files: notes.txt", items[1]["class_reason"]!.GetValue<string>());
        Assert.Equal(string.Empty, items[3]["class_reason"]!.GetValue<string>());
    }

    [Fact]
    public void Sc5_an_approved_sweep_removes_only_the_remove_items_and_the_count_drops_to_the_number_left()
    {
        Fixture();
        var carol = new CarolDouble(repo, clock);
        var listId = carol.MakeList(
            new ListedItem("worktree", "busy", "remove", "looks done"),
            new ListedItem("worktree", "dirty", "ask", "notes.txt"),
            new ListedItem("worktree", "locked", "keep", "in use"),
            new ListedItem("worktree", "stale", "remove", "merged, clean"));
        var store = new ColonyStore(RepositoryLocator.Locate(repo.MainPath), clock);
        Assert.Equal(ApprovalOutcome.Recorded, ApprovalService.Approve(repo.MainPath, store, "commander", listId, confirmedRestOverride: false).Outcome);

        carol.StartSweep(listId);
        var (removed, _) = carol.Sweep(listId);

        Assert.Equal(["stale"], removed);
        var after = TrashSection.Build(repo.MainPath, store, clock);
        Assert.Equal(["busy", "dirty", "locked"], after.Items.Select(i => i.Entry.Name));
        Assert.Equal(3, after.Count);
    }

    /// <summary>stale: merged and clean; busy: one commit not in main; dirty: an untracked file; locked: locked.</summary>
    private void Fixture()
    {
        repo.AddWorktree("stale", "stale-b");
        GitFactsTests.Commit(repo.AddWorktree("busy", "busy-b"), "unfinished");
        File.WriteAllText(Path.Combine(repo.AddWorktree("dirty", "dirty-b"), "notes.txt"), "draft");
        FixtureRepo.Git(repo.MainPath, "worktree", "lock", "--reason", "in use", repo.AddWorktree("locked", "locked-b"));
    }

    private List<JsonNode> Items() =>
        [.. TrashSection.Build(repo.MainPath, new ColonyStore(RepositoryLocator.Locate(repo.MainPath), clock), clock).ToJson()["trash"]!.AsArray().Select(i => i!)];

    private static TrashEntry Entry() =>
        new("worktree", "wt", "wt-b", "0123456789abcdef", "C:/x/wt", false, true, [], [], null);
}
