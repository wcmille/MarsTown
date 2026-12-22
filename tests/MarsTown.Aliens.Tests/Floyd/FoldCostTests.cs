using MarsTown.Aliens.Tests.Harness;

namespace MarsTown.Aliens.Tests.Floyd;

/// <summary>The fold's work grows with the events, not with their square (D7), counted, never timed.</summary>
public sealed class FoldCostTests
{
    [Fact]
    public void The_fold_looks_at_a_bounded_number_of_aliens_and_Floyds_per_event()
    {
        var rows = Hunts(300);
        var cost = new FoldCost();

        var colony = AlienProjector.Project(rows, null, cost);

        Assert.Equal(1200, colony.Aliens.Count);
        Assert.All(colony.Aliens, a => Assert.Equal(AlienState.Dead, a.State));
        Assert.InRange(cost.Visits, 0, 20L * rows.Count);
    }

    /// <summary>
    /// <paramref name="worktrees"/> hunts one after the other, each in a worktree of its own: Floyd starts, reports two
    /// bugs with tests, the tests fail, one more test fails, all three pass with a fix commit, the game runs, Floyd is done.
    /// </summary>
    private static IReadOnlyList<EventRow> Hunts(int worktrees)
    {
        var events = new EventScript();
        for (var i = 0; i < worktrees; i++)
        {
            var key = new WorktreeKey($"C:/repo/W{i}", $"b{i}");
            events.Add(Reports.Started(), key);
            events.Add(Reports.BugFound(new Bug($"B{i}a", "a", "N.C.A"), new Bug($"B{i}b", "b", "N.C.B")), key);
            events.Add(Reports.AgentResults(new Result("N.C.A", "red"), new Result("N.C.B", "red", $"B{i}b")), key);
            events.Add(Reports.AgentResults(new Result("N.C.C", "red"), new Result("N.C.D", "red")), key);
            events.Add(Reports.AgentResults(new Result("N.C.A", "green", null, $"c{i}"), new Result("N.C.B", "green", $"B{i}b", $"c{i}")), key);
            events.Add(Reports.AgentResults(new Result("N.C.C", "green", null, $"c{i}"), new Result("N.C.D", "green")), key);
            events.Add(Reports.GameResults(i, new Result("N.C.A", "green")), key);
            events.Add(Reports.Done(), key);
        }

        return events.Rows;
    }
}
