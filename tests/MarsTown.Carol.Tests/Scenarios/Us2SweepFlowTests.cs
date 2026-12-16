using MarsTown.Carol.Tests.Doubles;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Carol.Tests.Scenarios;

/// <summary>T018, US2: the beacon, the developer's approval, Carol's one-step sweep, the 48-hour rule, a stale list, a partial failure.</summary>
public sealed class Us2SweepFlowTests : IDisposable
{
    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();
    private readonly CarolDouble carol;

    public Us2SweepFlowTests()
    {
        carol = new CarolDouble(repo, clock);
        repo.AddWorktree("stale", "stale-b");
        FixtureRepo.Git(repo.MainPath, "branch", "old-x");
        FixtureRepo.Git(repo.MainPath, "branch", "old-y");
    }

    public void Dispose() => repo.Dispose();

    [Fact]
    public void Sc1_a_list_awaiting_approval_puts_a_beacon_at_the_colony_center_with_the_remove_count()
    {
        carol.MakeList();

        var json = View().ToJson();

        JsonAssert.Equal(
            """
            {"beacons":[{"kind":"carol-list","label":"Carol's list","count":3,"items":[],"place":"colony-center","state":"awaiting_approval",
              "remove_count":3,"waiting_for":[],"approvable":true,"rest_rule_overrides":[]}]}
            """,
            json["desk"]);
        Assert.Equal("awaiting_approval", json["trash_pile"]!["list_state"]!.GetValue<string>());
        Assert.Contains("Carol's list is waiting for approval: 3 to remove", View().Ticker);
    }

    [Fact]
    public void Sc2_the_developers_approval_is_one_event_and_the_beacon_shows_it_approved()
    {
        var listId = carol.MakeList();

        var result = Approve(listId);

        Assert.Equal(ApprovalOutcome.Recorded, result.Outcome);
        var approval = Assert.Single(carol.Store.History(new HistoryFilter { Agent = "Commander" }).Rows);
        Assert.Equal("commander", approval["actor"]!.GetValue<string>());
        Assert.Equal("trash-area", approval["place_type"]!.GetValue<string>());
        JsonAssert.Equal($$"""{"type":"carol_approval","list_id":{{listId}},"remove_count":3,"overrides_rest_rule":[]}""", approval["detail"]);
        var view = View();
        Assert.Equal(("approved", "approved_ready", false), (view.ListState, view.Beacon!.State, view.Beacon.Approvable));
        Assert.Contains("The developer approved Carol's list", view.Ticker);
    }

    [Fact]
    public void Sc3_sc4_while_carol_sweeps_the_count_stays_whole_and_after_done_every_item_is_gone_at_once()
    {
        var listId = carol.MakeList();
        Approve(listId);
        carol.StartSweep(listId);
        FixtureRepo.Git(repo.MainPath, "branch", "-d", "old-x"); // Carol is partway

        var during = View();

        Assert.Equal((3, 3, "sweeping", "sweeping"), (during.Count, during.PileSize, during.ListState, during.Beacon!.State));

        carol.Sweep(listId);
        var after = View();

        Assert.Equal((0, "none"), (after.Count, after.ListState));
        Assert.Null(after.Beacon);
        Assert.False(after.ToJson().ContainsKey("desk"));
    }

    [Fact]
    public void Sc5_a_list_made_10_hours_after_the_last_needs_a_confirmation_naming_each_remove_item()
    {
        carol.MakeList();
        clock.Advance(TimeSpan.FromHours(10));
        var listId = carol.MakeList();

        Assert.Equal(["stale", "old-x", "old-y"], View().Beacon!.RestRuleOverrides);
        var unconfirmed = Approve(listId);

        Assert.Equal(ApprovalOutcome.NeedsConfirmation, unconfirmed.Outcome);
        Assert.Equal(["stale", "old-x", "old-y"], unconfirmed.Names);
        Assert.Empty(carol.Store.History(new HistoryFilter { Agent = "Commander" }).Rows);

        var confirmed = Approve(listId, confirmed: true);

        Assert.Equal(ApprovalOutcome.Recorded, confirmed.Outcome);
        var detail = Assert.Single(carol.Store.History(new HistoryFilter { Agent = "Commander" }).Rows)["detail"]!;
        Assert.Equal(["stale", "old-x", "old-y"], detail["overrides_rest_rule"]!.AsArray().Select(n => n!.GetValue<string>()));
    }

    [Fact]
    public void Sc6_a_list_made_more_than_48_hours_after_the_last_names_no_item_and_approval_proceeds()
    {
        carol.MakeList();
        clock.Advance(TimeSpan.FromHours(49));
        var listId = carol.MakeList();

        Assert.Empty(View().Beacon!.RestRuleOverrides);
        Assert.Equal(ApprovalOutcome.Recorded, Approve(listId).Outcome);
    }

    [Fact]
    public void Sc7_a_list_made_before_the_repo_changed_is_stale_and_cannot_be_approved_until_a_fresh_list()
    {
        var oldList = carol.MakeList();
        FixtureRepo.Git(repo.MainPath, "branch", "new-z");

        var view = View();

        Assert.Equal(("stale", "stale", false), (view.ListState, view.Beacon!.State, view.Beacon.Approvable));
        Assert.Equal(ApprovalOutcome.Stale, Approve(oldList).Outcome);
        Assert.Empty(carol.Store.History(new HistoryFilter { Agent = "Commander" }).Rows);

        var fresh = carol.MakeList();

        Assert.True(View().Beacon!.Approvable);
        Assert.Equal(ApprovalOutcome.NotAwaiting, Approve(oldList).Outcome);
        Assert.Equal(ApprovalOutcome.Recorded, Approve(fresh, confirmed: true).Outcome); // listed again within 48 hours
    }

    [Fact]
    public void Sc8_a_sweep_that_fails_partway_leaves_the_real_state_and_puts_the_failure_in_the_ticker()
    {
        var listId = carol.MakeList();
        Approve(listId);
        carol.FailOn("old-y");
        carol.StartSweep(listId);
        carol.Sweep(listId);

        var view = View();

        Assert.Equal((1, "swept"), (view.Count, view.ListState));
        Assert.Equal(["old-y"], view.Items.Select(i => i.Entry.Name));
        Assert.Null(view.Beacon);
        Assert.Contains("Carol could not remove old-y: git refused the removal", view.Ticker);
        Assert.Contains("Carol swept 2 items", view.Ticker);
    }

    [Fact]
    public void An_item_removed_by_hand_before_the_sweep_simply_disappears_and_is_not_claimed()
    {
        var listId = carol.MakeList();
        Approve(listId);
        FixtureRepo.Git(repo.MainPath, "branch", "-d", "old-x");

        Assert.Equal((2, "approved"), (View().Count, View().ListState));

        carol.StartSweep(listId);
        var (removed, _) = carol.Sweep(listId);

        Assert.Equal(["stale", "old-y"], removed);
        Assert.Equal(0, View().Count);
    }

    [Fact]
    public void Approving_when_no_list_awaits_is_not_awaiting_and_writes_nothing()
    {
        Assert.Equal(ApprovalOutcome.NotAwaiting, Approve(42).Outcome);
        Assert.Empty(carol.Store.History(new HistoryFilter { Agent = "Commander" }).Rows);
    }

    private TrashView View() => TrashSection.Build(repo.MainPath, carol.Store, clock);

    private ApprovalResult Approve(long listId, bool confirmed = false) =>
        ApprovalService.Approve(repo.MainPath, carol.Store, "commander", listId, confirmed);
}
