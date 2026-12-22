using static MarsTown.Sound.Tests.SoundFactsTests;

namespace MarsTown.Sound.Tests;

/// <summary>015 US1, US2, FR-003 to FR-005, FR-011 and D3: the pure decider, with an injected game time.</summary>
public sealed class SoundDeciderTests
{
    private static TimeSpan At(int seconds) => TimeSpan.FromSeconds(seconds);

    private static SoundFrame Events(params (long Id, SoundKind Kind)[] events) => new([.. events.Select(e => new SoundEvent(e.Id, e.Kind))], null);

    private static SoundDecider Opened(SoundFrame first)
    {
        var decider = new SoundDecider();
        Assert.Empty(decider.Decide(first, TimeSpan.Zero));
        return decider;
    }

    [Fact]
    public void Opening_over_a_long_history_is_silent_then_one_new_event_sounds_once()
    {
        // US2 sc.1 and 2, SC-002.
        var decider = Opened(History.Started(50));
        Assert.Equal([SoundKind.AgentStarts], decider.Decide(History.Started(51), At(2)));
    }

    [Fact]
    public void A_frame_with_no_new_events_is_silent_and_an_event_never_sounds_twice()
    {
        // US1 sc.3 and 4.
        var decider = Opened(History.Started(3));
        Assert.Empty(decider.Decide(History.Started(3), At(2)));
        Assert.Equal([SoundKind.AgentStarts], decider.Decide(History.Started(4), At(4)));
        Assert.Empty(decider.Decide(History.Started(4), At(6)));
    }

    [Fact]
    public void One_sound_per_enabled_kind()
    {
        // SC-001: each enabled event kind sounds exactly once.
        foreach (var row in SoundTable.Default.Where(r => r.Enabled))
        {
            var decider = Opened(Events((1, SoundKind.AgentStarts)));
            Assert.Equal([row.Kind], decider.Decide(Events((1, SoundKind.AgentStarts), (2, row.Kind)), At(2)));
        }
    }

    [Fact]
    public void Disabled_kinds_are_silent()
    {
        var decider = Opened(Events());
        Assert.Empty(decider.Decide(Events((1, SoundKind.MarkPlanned), (2, SoundKind.TrashPiles), (3, SoundKind.WatneyDeclines), (4, SoundKind.HouseChanges)), At(2)));
    }

    [Fact]
    public void Two_events_of_one_kind_in_a_frame_merge()
    {
        // US1 sc.2.
        var decider = Opened(Events());
        Assert.Equal([SoundKind.TestGreen], decider.Decide(Events((1, SoundKind.TestGreen), (2, SoundKind.TestGreen)), At(2)));
    }

    [Fact]
    public void Twenty_events_give_at_most_three_and_none_is_queued()
    {
        // US2 sc.3, SC-003.
        var decider = Opened(Events());
        var kinds = new[] { SoundKind.SolRollover, SoundKind.TestGreen, SoundKind.TestRed, SoundKind.DecisionRequest, SoundKind.AlienDies, SoundKind.AlienFound, SoundKind.FeatureDone, SoundKind.TaskComplete, SoundKind.AgentStarts };
        var twenty = Events([.. Enumerable.Range(1, 20).Select(i => ((long)i, kinds[i % kinds.Length]))]);
        Assert.Equal([SoundKind.AgentStarts, SoundKind.TaskComplete, SoundKind.FeatureDone], decider.Decide(twenty, At(2)));
        Assert.Empty(decider.Decide(twenty, At(4)));
    }

    [Fact]
    public void The_same_kind_waits_250_ms()
    {
        var decider = Opened(Events());
        Assert.Equal([SoundKind.AgentStarts], decider.Decide(Events((1, SoundKind.AgentStarts)), At(2)));
        Assert.Empty(decider.Decide(Events((2, SoundKind.AgentStarts)), At(2) + TimeSpan.FromMilliseconds(249)));
        Assert.Equal([SoundKind.AgentStarts], decider.Decide(Events((3, SoundKind.AgentStarts)), At(2) + TimeSpan.FromMilliseconds(500)));
    }

    [Fact]
    public void A_kind_held_back_by_the_gap_leaves_room_for_another()
    {
        var decider = Opened(Events());
        decider.Decide(Events((1, SoundKind.AgentStarts)), At(2));
        var next = decider.Decide(Events((2, SoundKind.AgentStarts), (3, SoundKind.AlienFound), (4, SoundKind.TestRed), (5, SoundKind.TestGreen)), At(2) + TimeSpan.FromMilliseconds(100));
        Assert.Equal([SoundKind.AlienFound, SoundKind.TestRed, SoundKind.TestGreen], next);
    }

    [Fact]
    public void Fact_changes_sound_after_the_opening()
    {
        var decider = Opened(new SoundFrame([], SoundFacts.From(View([Feature("001", 1)]))));
        Assert.Equal([SoundKind.TaskComplete], decider.Decide(new SoundFrame([], SoundFacts.From(View([Feature("001", 2)]))), At(2)));
    }

    [Fact]
    public void Opening_with_changed_facts_is_silent()
    {
        var decider = new SoundDecider();
        Assert.Empty(decider.Decide(new SoundFrame([new SoundEvent(1, SoundKind.AgentStarts)], SoundFacts.From(View([Feature("001", 9, "Done")]))), TimeSpan.Zero));
    }

    [Fact]
    public void A_replay_is_silent_and_the_live_frame_after_it_too()
    {
        // FR-011, US2 sc.4: the time-lapse shows past states; they are not new events.
        var decider = Opened(new SoundFrame([new SoundEvent(1, SoundKind.AgentStarts)], SoundFacts.From(View([Feature("001", 5)]))));
        Assert.Empty(decider.Decide(new SoundFrame([new SoundEvent(2, SoundKind.AlienFound)], SoundFacts.From(View([Feature("001", 1)])), Replay: true), At(2)));
        Assert.Empty(decider.Decide(new SoundFrame([new SoundEvent(2, SoundKind.AlienFound)], SoundFacts.From(View([Feature("001", 5)]))), At(4)));
    }

    [Fact]
    public void Facts_that_return_after_a_missing_or_stale_state_are_silent()
    {
        // FR-011: a stale or missing-data state that clears is not new.
        var decider = Opened(new SoundFrame([], SoundFacts.From(View([Feature("001", 1)]))));
        Assert.Empty(decider.Decide(new SoundFrame([], null), At(2)));
        Assert.Empty(decider.Decide(new SoundFrame([], SoundFacts.From(View([Feature("001", 4)]))), At(4)));
    }

    [Fact]
    public void An_unreadable_store_then_the_same_history_is_silent()
    {
        // Edge case: events read again after a refresh or reconnect are not new (decided by id, not by "the list changed").
        var decider = Opened(History.Started(10));
        Assert.Empty(decider.Decide(Events(), At(2)));
        Assert.Empty(decider.Decide(History.Started(10), At(4)));
        Assert.Empty(decider.Decide(History.Started(5), At(6)));
    }

    [Fact]
    public void Reset_makes_the_next_frame_an_opening()
    {
        var decider = Opened(History.Started(3));
        decider.Reset();
        Assert.Empty(decider.Decide(History.Started(80), At(2)));
        Assert.Equal([SoundKind.AgentStarts], decider.Decide(History.Started(81), At(4)));
    }

    [Fact]
    public void Muting_is_not_the_deciders_business_so_events_are_marked_seen_anyway()
    {
        // US3 sc.1: the decider runs while muted, so unmuting does not replay old events.
        var decider = Opened(History.Started(1));
        Assert.Equal([SoundKind.AgentStarts], decider.Decide(History.Started(2), At(2)));
        Assert.Empty(decider.Decide(History.Started(2), At(10)));
    }
}
