using static MarsTown.Aliens.Tests.Harness.EventScript;

namespace MarsTown.Aliens.Tests;

/// <summary>T007: the site's shapes and count label (US1 sc.4 and sc.5, FR-016; data-model.md AlienSiteLayout).</summary>
public sealed class LayoutTests
{
    private static Alien Make(int n, AlienState state, WorktreeKey? worktree = null, bool stale = false) =>
        new($"{n}-0", worktree ?? W1, AlienSource.FloydReport, $"B{n}", "bug", null, state, null, stale, []);

    private static AlienColony Colony(IEnumerable<Alien> aliens, FloydState floyd = FloydState.AtSite) =>
        AlienColony.Empty with { Aliens = [.. aliens], Floyds = new Dictionary<string, FloydState> { [W1.WorktreePath] = floyd } };

    private static AlienColony Open(int count) => Colony(Enumerable.Range(1, count).Select(n => Make(n, AlienState.Open)));

    [Fact]
    public void Us1_sc4_three_aliens_give_three_shapes_and_the_label_3()
    {
        var view = AlienSiteLayout.Build(Open(3));

        Assert.Equal(3, view.Shapes.Count);
        Assert.Equal(3, view.CountLabel);
        Assert.Equal(3, view.Count);
        Assert.Equal([0, 1, 2], view.Shapes.Select(s => s.Slot));
        Assert.Equal(FloydState.AtSite, view.Floyd);
    }

    [Fact]
    public void Us1_sc5_twenty_aliens_give_twelve_shapes_and_the_label_20_and_the_data_keeps_all_20()
    {
        var colony = Open(20);

        var view = AlienSiteLayout.Build(colony);

        Assert.Equal(AlienSiteLayout.MaxShapes, view.Shapes.Count);
        Assert.Equal(20, view.CountLabel);
        Assert.Equal(20, view.Count);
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

        var view = AlienSiteLayout.Build(colony);

        Assert.Equal(["5-0", "2-0", "7-0", "4-0", "6-0", "1-0", "3-0"], view.Shapes.Select(s => s.AlienId));
        Assert.Equal(Enumerable.Range(0, 7), view.Shapes.Select(s => s.Slot));
    }

    [Fact]
    public void Each_state_has_its_posture()
    {
        var colony = Colony([Make(1, AlienState.Open), Make(2, AlienState.Wounded), Make(3, AlienState.Dead), Make(4, AlienState.ClosedLost)]);

        var view = AlienSiteLayout.Build(colony);

        Assert.Equal(
            [(AlienState.Open, AlienPosture.Upright), (AlienState.Wounded, AlienPosture.Tilted), (AlienState.Dead, AlienPosture.Flat), (AlienState.ClosedLost, AlienPosture.Outline)],
            view.Shapes.Select(s => (s.State, s.Posture)));
    }

    [Fact]
    public void The_label_counts_open_and_wounded_only_and_the_count_counts_every_alien()
    {
        var colony = Colony([Make(1, AlienState.Open), Make(2, AlienState.Wounded), Make(3, AlienState.Dead), Make(4, AlienState.ClosedLost), Make(5, AlienState.Open)]);

        var view = AlienSiteLayout.Build(colony);

        Assert.Equal(3, view.CountLabel);
        Assert.Equal(3, view.OpenWounded);
        Assert.Equal(5, view.Count);
    }

    [Fact]
    public void Twelve_shapes_take_the_active_aliens_first_so_the_dead_are_cut_before_the_open()
    {
        var aliens = Enumerable.Range(1, 10).Select(n => Make(n, AlienState.Dead)).Concat(Enumerable.Range(11, 5).Select(n => Make(n, AlienState.Open)));

        var view = AlienSiteLayout.Build(Colony(aliens));

        Assert.Equal(5, view.Shapes.Count(s => s.State == AlienState.Open));
        Assert.Equal(7, view.Shapes.Count(s => s.State == AlienState.Dead));
        Assert.Equal(5, view.CountLabel);
    }

    [Fact]
    public void No_alien_gives_no_shape_and_no_label()
    {
        var view = AlienSiteLayout.Build(Colony([], FloydState.Hunting));

        Assert.Empty(view.Shapes);
        Assert.Null(view.CountLabel);
        Assert.Equal(0, view.Count);
        Assert.Equal(FloydState.Hunting, view.Floyd);
    }

    [Fact]
    public void A_shape_carries_its_worktree_source_and_stale_mark_and_the_site_is_stale_when_a_worktree_is()
    {
        var failing = new Alien("9-t0", W2, AlienSource.FailingTest, null, null, "N.C.M", AlienState.Wounded, null, true, []);
        var colony = Colony([failing]) with { StaleWorktrees = [W2] };

        var view = AlienSiteLayout.Build(colony);

        Assert.Equal(new AlienShape("9-t0", AlienState.Wounded, AlienPosture.Tilted, true, AlienSource.FailingTest, W2, 0), Assert.Single(view.Shapes));
        Assert.True(view.Stale);
        Assert.False(AlienSiteLayout.Build(Open(1)).Stale);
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
        var colony = Colony([Make(1, AlienState.Open), Make(2, AlienState.Wounded), Make(3, AlienState.Dead)]);

        var one = AlienSiteLayout.Build(colony);
        var two = AlienSiteLayout.Build(colony);

        Assert.Equal(one.Shapes, two.Shapes);
        Assert.Equal(one.ToJson().ToJsonString(), two.ToJson().ToJsonString());
    }
}
