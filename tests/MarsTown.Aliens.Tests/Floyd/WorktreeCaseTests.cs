using MarsTown.Aliens.Tests.Harness;
using static MarsTown.Aliens.Tests.Harness.EventScript;

namespace MarsTown.Aliens.Tests.Floyd;

/// <summary>FR-017: one worktree path is one Floyd, compared ignoring case; the alien of a test is one alien.</summary>
public sealed class WorktreeCaseTests
{
    [Fact]
    public void A_red_result_from_the_same_path_in_another_case_wounds_the_alien_of_that_test()
    {
        var events = new EventScript();
        events.Add(Reports.Started());
        events.Add(Reports.BugFound(new Bug("B1", "x", "N.C.M")));

        events.Add(Reports.AgentResults(new Result("N.C.M", "red")), new WorktreeKey(W1.WorktreePath.ToUpperInvariant(), W1.Branch));

        var alien = Assert.Single(events.Project().Aliens);
        Assert.Equal(AlienState.Wounded, alien.State);
    }
}
