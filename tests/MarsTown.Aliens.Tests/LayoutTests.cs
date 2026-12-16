using static MarsTown.Aliens.Tests.Harness.EventScript;

namespace MarsTown.Aliens.Tests;

/// <summary>
/// T007 and T043: each site's shapes and count label (US1 sc.4 and sc.5, US5 sc.1 and sc.6, FR-016, FR-020;
/// data-model.md AlienSiteLayout). The single-site cases read the first site.
/// </summary>
public sealed class LayoutTests
{
    private static Alien Make(int n, AlienState state, WorktreeKey? worktree = null, bool stale = false) =>
        new($"{n}-0", worktree ?? W1, AlienSource.FloydReport, $"B{n}", "bug", null, state, null, stale, []);

    private static AlienSite Site(IEnumerable<Alien> aliens, WorktreeKey? worktree = null, FloydState floyd = FloydState.AtSite, int index = 0) =>
        new((worktree ?? W1).WorktreePath, (worktree ?? W1).Branch, floyd, [.. aliens], index);

    private static AlienColony Colony(params AlienSite[] sites) =>
        AlienColony.Empty with { Aliens = [.. sites.SelectMany(s => s.Aliens)], Sites = sites };

    private static AlienColony Colony(IEnumerable<Alien> aliens, FloydState floyd = FloydState.AtSite) => Colony(Site(aliens, floyd: floyd));

    private static AlienColony Open(int count) => Colony(Enumerable.Range(1, count).Select(n => Make(n, AlienState.Open)));

    private static AlienSiteView First(AlienColony colony) => AlienSiteLayout.Build(colony).Sites[0];

    [Fact]
    public void Us1_sc4_three_aliens_give_three_shapes_and_the_label_3()
    {
        var view = First(Open(3));

        Assert.Equal(3, view.Shapes.Count);
        Assert.Equal(3, view.CountLabel);
        Assert.Equal(3, view.Count);
        Assert.Equal([0, 1, 2], view.Shapes.Select(s => s.Slot));
        Assert.Equal(FloydState.AtSite, view.Floyd);
        Assert.Equal((0, W1.WorktreePath, W1.Branch), (view.Index, view.WorktreePath, view.Branch));
    }

    [Fact]
    public void Us1_sc5_twenty_aliens_give_twelve_shapes_and_the_label_20_and_the_data_keeps_all_20()
    {
        var colony = Open(20);

        var all = AlienSiteLayout.Build(colony);
        var view = all.Sites[0];

        Assert.Equal(AlienSiteLayout.MaxShapes, view.Shapes.Count);
        Assert.Equal(20, view.CountLabel);
        Assert.Equal(20, view.Count);
        Assert.Equal(20, all.Count);
        Assert.Equal(20, colony.Aliens.Count);
        Assert.Equal(Enumerable.Range(0, 12), view.Shapes.Select(s => s.Slot));
    }

    [Fact]
    public void Shapes_are_ordered_open_wounded_dead_closed_and_newest_first_inside_each()
    {
        var colony = Colony(
        [
            Make(1, AlienState.Dead), Make(2, AlienState.Open), Make(3, AlienState.ClosedLost), Make(4, AlienState.Wounded),
            Make(5, AlienState.Open), Make(6, AlienState.Dead), Make(7, AlienState.Wounded),
        ]);

        var view = First(colony);

        Assert.Equal(["5-0", "2-0", "7-0", "4-0", "6-0", "1-0", "3-0"], view.Shapes.Select(s => s.AlienId));
        Assert.Equal(Enumerable.Range(0, 7), view.Shapes.Select(s => s.Slot));
    }

    [Fact]
    public void Each_state_has_its_posture()
    {
        var colony = Colony([Make(1, AlienState.Open), Make(2, AlienState.Wounded), Make(3, AlienState.Dead), Make(4, AlienState.ClosedLost)]);

        Assert.Equal(
            [(AlienState.Open, AlienPosture.Upright), (AlienState.Wounded, AlienPosture.Tilted), (AlienState.Dead, AlienPosture.Flat), (AlienState.ClosedLost, AlienPosture.Outline)],
            First(colony).Shapes.Select(s => (s.State, s.Posture)));
    }

    [Fact]
    public void The_label_counts_open_and_wounded_only_and_the_count_counts_every_alien()
    {
        var colony = Colony([Make(1, AlienState.Open), Make(2, AlienState.Wounded), Make(3, AlienState.Dead), Make(4, AlienState.ClosedLost), Make(5, AlienState.Open)]);

        var all = AlienSiteLayout.Build(colony);

        Assert.Equal((3, 3, 5), (all.Sites[0].CountLabel, all.Sites[0].OpenWounded, all.Sites[0].Count));
        Assert.Equal((5, 3), (all.Count, all.OpenWounded));
    }

    [Fact]
    public void Twelve_shapes_take_the_active_aliens_first_so_the_dead_are_cut_before_the_open()
    {
        var aliens = Enumerable.Range(1, 10).Select(n => Make(n, AlienState.Dead)).Concat(Enumerable.Range(11, 5).Select(n => Make(n, AlienState.Open)));

        var view = First(Colony(aliens));

        Assert.Equal(5, view.Shapes.Count(s => s.State == AlienState.Open));
        Assert.Equal(7, view.Shapes.Count(s => s.State == AlienState.Dead));
        Assert.Equal(5, view.CountLabel);
    }

    [Fact]
    public void A_hunting_site_with_no_alien_has_no_shape_and_no_label_and_no_site_gives_nothing()
    {
        var view = First(Colony([], FloydState.Hunting));

        Assert.Empty(view.Shapes);
        Assert.Null(view.CountLabel);
        Assert.Equal((0, FloydState.Hunting), (view.Count, view.Floyd));

        var none = AlienSiteLayout.Build(AlienColony.Empty);
        Assert.Empty(none.Sites);
        Assert.False(none.IsShown);
    }

    [Fact]
    public void A_shape_carries_its_worktree_source_and_stale_mark_and_its_site_is_stale_when_its_worktree_is()
    {
        var failing = new Alien("9-t0", W2, AlienSource.FailingTest, null, null, "N.C.M", AlienState.Wounded, null, true, []);
        var colony = Colony(Site([Make(1, AlienState.Open)]), Site([failing], W2, FloydState.Home, 1)) with { StaleWorktrees = [W2] };

        var all = AlienSiteLayout.Build(colony);

        Assert.Equal(new AlienShape("9-t0", AlienState.Wounded, AlienPosture.Tilted, true, AlienSource.FailingTest, W2, 0), Assert.Single(all.Sites[1].Shapes));
        Assert.Equal([false, true], all.Sites.Select(s => s.Stale));
        Assert.True(all.Stale);
    }

    [Fact]
    public void Us5_sc1_each_site_has_its_own_shapes_slots_and_label()
    {
        var colony = Colony(
            Site(Enumerable.Range(1, 3).Select(n => Make(n, AlienState.Open))),
            Site(Enumerable.Range(10, 20).Select(n => Make(n, AlienState.Open, W2)), W2, index: 1));

        var all = AlienSiteLayout.Build(colony);

        Assert.Equal([(0, 3, 3), (1, 12, 20)], all.Sites.Select(s => (s.Index, s.Shapes.Count, s.CountLabel ?? -1)));
        Assert.Equal(Enumerable.Range(0, 12), all.Sites[1].Shapes.Select(s => s.Slot));
        Assert.Equal((23, 23), (all.Count, all.OpenWounded));
    }

    [Fact]
    public void Us5_sc6_seven_sites_give_six_and_the_hidden_seventh_is_counted()
    {
        var sites = Enumerable.Range(0, 7)
            .Select(i => Site(Enumerable.Range(1, i + 1).Select(n => Make((i * 100) + n, AlienState.Open, new WorktreeKey($"C:/repo/W{i}", "b"))), new WorktreeKey($"C:/repo/W{i}", "b"), index: i))
            .ToArray();

        var all = AlienSiteLayout.Build(Colony(sites));

        Assert.Equal(AlienSiteLayout.MaxSites, all.Sites.Count);
        Assert.Equal(Enumerable.Range(0, 6).Select(i => $"C:/repo/W{i}"), all.Sites.Select(s => s.WorktreePath));
        Assert.Equal((1, 7), (all.HiddenSites, all.HiddenOpenWounded));
        Assert.Equal(28, all.Count);
    }

    [Fact]
    public void The_tracked_tests_are_listed_in_order()
    {
        var colony = Open(1) with { TrackedTests = new HashSet<string>(["N.C.b", "N.C.a"], StringComparer.Ordinal) };

        Assert.Equal(["N.C.a", "N.C.b"], AlienSiteLayout.Build(colony).TrackedTests);
    }

    [Fact]
    public void The_same_input_gives_the_same_layout()
    {
        var colony = Colony(Site([Make(1, AlienState.Open), Make(2, AlienState.Wounded)]), Site([Make(3, AlienState.Dead, W2)], W2, index: 1));

        var one = AlienSiteLayout.Build(colony);
        var two = AlienSiteLayout.Build(colony);

        Assert.Equal(one.ToJson().ToJsonString(), two.ToJson().ToJsonString());
        Assert.Equal(2, one.Sites.Count);
    }
}
