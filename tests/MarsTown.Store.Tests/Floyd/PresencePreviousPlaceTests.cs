using MarsTown.Presence;
using MarsTown.Store.Tests.Scenarios.Presence;

namespace MarsTown.Store.Tests.Floyd;

public sealed class PresencePreviousPlaceTests
{
    [Fact]
    public void Done_without_place_after_expiry_gap_does_not_walk_from_old_place()
    {
        using var scenario = new PresenceScenario("wt1");
        // Agent works at a construction site, then goes silent past expiry, then sends done with no place_type.
        scenario.Report("wt1", "Hodor", "started", feature: PresenceScenario.Feature004, placeType: "construction-site");
        scenario.Clock.Advance(PresenceSettings.DefaultExpiry + TimeSpan.FromMinutes(1));
        scenario.Report("wt1", "Hodor", "done", feature: null, placeType: null);

        var snapshot = scenario.Calculator().Snapshot();
        var row = Assert.Single(snapshot.Rows, r => r.Agent == "Hodor");

        Assert.Equal(AgentState.Sleeping, row.State);
        Assert.Null(row.Walk);
    }
}
