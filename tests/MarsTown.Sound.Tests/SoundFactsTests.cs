using MarsTown.Scene;

namespace MarsTown.Sound.Tests;

/// <summary>015 plan.md: the state changes that sound (task complete, feature done, alien dies, a house built or gone).</summary>
public sealed class SoundFactsTests
{
    internal static FeatureView Feature(string id, int done, string status = "In progress", int? tentative = null) =>
        new(id, null, id, status, true, "solid", done, 5, false, 0.5) { TasksTentativeDone = tentative };

    internal static ColonyView View(IReadOnlyList<FeatureView> features, params (string Id, string State)[] aliens)
    {
        var view = ColonyView.Empty with { Features = features };
        if (aliens.Length == 0)
        {
            return view;
        }

        var shapes = aliens.Select((a, i) => new AlienShapeView(a.Id, a.State, "stand", false, null, null, null, i)).ToArray();
        var site = new AlienSiteView(0, "w", null, "home", shapes.Length, 0, false, [.. shapes]);
        return view with { Alien = new AlienSitesView(shapes.Length, 0, false, [site], 0, 0) };
    }

    private static IReadOnlyList<SoundKind> Changes(ColonyView before, ColonyView after) =>
        SoundFacts.Changes(SoundFacts.From(before), SoundFacts.From(after));

    [Fact]
    public void A_done_count_going_up_is_a_task_complete()
    {
        Assert.Equal([SoundKind.TaskComplete], Changes(View([Feature("001", 2)]), View([Feature("001", 3)])));
    }

    [Fact]
    public void A_tentative_done_count_counts_and_its_merge_does_not_sound_again()
    {
        Assert.Equal([SoundKind.TaskComplete], Changes(View([Feature("001", 2)]), View([Feature("001", 2, tentative: 3)])));
        Assert.Empty(Changes(View([Feature("001", 2, tentative: 3)]), View([Feature("001", 3)])));
    }

    [Fact]
    public void A_status_that_becomes_done_is_a_feature_done()
    {
        Assert.Equal([SoundKind.FeatureDone], Changes(View([Feature("001", 5, "Built")]), View([Feature("001", 5, "Done")])));
        Assert.Empty(Changes(View([Feature("001", 5, "Done")]), View([Feature("001", 5, "Done")])));
    }

    [Fact]
    public void An_alien_that_becomes_dead_is_an_alien_dies()
    {
        Assert.Equal([SoundKind.AlienDies], Changes(View([Feature("001", 1)], ("a1", "wounded")), View([Feature("001", 1)], ("a1", "dead"))));
    }

    [Fact]
    public void A_dead_alien_seen_for_the_first_time_or_leaving_is_silent()
    {
        Assert.Empty(Changes(View([Feature("001", 1)]), View([Feature("001", 1)], ("a1", "dead"))));
        Assert.Empty(Changes(View([Feature("001", 1)], ("a1", "dead")), View([Feature("001", 1)])));
    }

    [Fact]
    public void A_feature_that_appears_or_leaves_is_a_house_change()
    {
        Assert.Equal([SoundKind.HouseChanges], Changes(View([Feature("001", 1)]), View([Feature("001", 1), Feature("002", 0)])));
        Assert.Equal([SoundKind.HouseChanges], Changes(View([Feature("001", 1), Feature("002", 0)]), View([Feature("001", 1)])));
    }

    [Fact]
    public void Several_changes_give_each_kind_once()
    {
        var before = View([Feature("001", 1), Feature("002", 1, "Built")]);
        var after = View([Feature("001", 3), Feature("002", 2, "Done")]);
        Assert.Equal([SoundKind.TaskComplete, SoundKind.FeatureDone], Changes(before, after));
    }

    [Fact]
    public void No_colony_has_no_facts_and_changes_need_both_sides()
    {
        Assert.Null(SoundFacts.From(ColonyView.Empty));
        Assert.Null(SoundFacts.From(View([Feature("001", 1)]) with { Refusal = "not a project" }));
        Assert.NotNull(SoundFacts.From(View([Feature("001", 1)])));
        Assert.Empty(SoundFacts.Changes(null, SoundFacts.From(View([Feature("001", 3)]))));
        Assert.Empty(SoundFacts.Changes(SoundFacts.From(View([Feature("001", 1)])), null));
    }
}
