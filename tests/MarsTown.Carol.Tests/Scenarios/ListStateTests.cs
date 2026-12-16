using MarsTown.Carol.Git;

namespace MarsTown.Carol.Tests.Scenarios;

/// <summary>T020: the list state table and transitions of data-model.md, on hand-made histories.</summary>
public sealed class ListStateTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void No_list_is_none() =>
        Assert.Equal(ListState.None, ListState.Of(History(), "fp", 3));

    [Fact]
    public void A_list_whose_fingerprint_matches_awaits_approval_and_one_that_differs_is_stale()
    {
        var history = History(lists: [List(1, "fp")]);

        Assert.Equal(ListState.AwaitingApproval, ListState.Of(history, "fp", 3));
        Assert.Equal(ListState.Stale, ListState.Of(history, "other", 3));
    }

    [Fact]
    public void An_approval_makes_it_approved_and_an_approved_list_is_not_stale()
    {
        var history = History(lists: [List(1, "fp")], approvals: [new CarolApproval(2, 1, [])]);

        Assert.Equal(ListState.Approved, ListState.Of(history, "fp", 3));
        Assert.Equal(ListState.Approved, ListState.Of(history, "other", 2));
    }

    [Fact]
    public void A_started_sweep_is_sweeping_and_a_done_sweep_is_swept_even_with_no_item_left_in_git_while_sweeping()
    {
        var started = History(lists: [List(1, "fp")], approvals: [new CarolApproval(2, 1, [])], sweeps: [Sweep(3, 1, done: false)]);
        var done = History(lists: [List(1, "fp")], approvals: [new CarolApproval(2, 1, [])], sweeps: [Sweep(3, 1, done: false), Sweep(4, 1, done: true)]);

        Assert.Equal(ListState.Sweeping, ListState.Of(started, "other", 0));
        Assert.Equal(ListState.Swept, ListState.Of(done, "other", 1));
        Assert.Equal(ListState.None, ListState.Of(done, "other", 0));
    }

    [Fact]
    public void A_new_list_restarts_the_states_and_an_approval_or_sweep_of_an_older_list_is_ignored()
    {
        var history = History(
            lists: [List(1, "old"), List(5, "fp")],
            approvals: [new CarolApproval(2, 1, [])],
            sweeps: [Sweep(3, 1, done: false), Sweep(4, 1, done: true)]);

        Assert.Equal(ListState.AwaitingApproval, ListState.Of(history, "fp", 2));
    }

    [Fact]
    public void An_empty_trash_with_an_unapproved_list_is_none()
    {
        var history = History(lists: [List(1, "fp")]);

        Assert.Equal(ListState.None, ListState.Of(history, "fp", 0));
    }

    [Fact]
    public void The_fingerprint_is_sha256_of_the_sorted_kind_name_head_lines()
    {
        TrashEntry Item(string kind, string name, string head) => new(kind, name, null, head, null, false, true, [], [], null);

        var fingerprint = GitFacts.Fingerprint([Item("worktree", "b", "2"), Item("branch", "a", "1")]);
        var reordered = GitFacts.Fingerprint([Item("branch", "a", "1"), Item("worktree", "b", "2")]);

        Assert.Equal(64, fingerprint.Length);
        Assert.Equal(Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData("branch|a|1\nworktree|b|2"u8)), fingerprint);
        Assert.Equal(fingerprint, reordered);
    }

    private static CarolList List(long id, string fingerprint) => new(id, T0.AddMinutes(id), fingerprint, []);

    private static CarolSweep Sweep(long id, long listId, bool done) => new(id, listId, done, [], []);

    private static CarolHistory History(CarolList[]? lists = null, CarolApproval[]? approvals = null, CarolSweep[]? sweeps = null) =>
        new(lists ?? [], approvals ?? [], sweeps ?? []);
}
