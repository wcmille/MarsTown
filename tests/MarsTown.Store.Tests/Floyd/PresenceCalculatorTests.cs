using MarsTown.Presence;
using MarsTown.Store.Tests.Harness;
using MarsTown.Store.Tests.Scenarios.Presence;

namespace MarsTown.Store.Tests.Floyd;

public sealed class PresenceCalculatorTests
{
    [Fact]
    public void Snapshot_returns_missing_when_events_table_is_missing()
    {
        using var scenario = new PresenceScenario();
        scenario.Report("main", "Hodor", "started", feature: PresenceScenario.Feature004, placeType: "construction-site");
        using (var db = scenario.Script.OpenDatabase())
        {
            DirectSql.Execute(db, "DROP TABLE events;");
        }

        var snapshot = scenario.Calculator().Snapshot();

        Assert.Equal([PresenceCalculator.PresenceDataMissing], snapshot.Warnings);
        Assert.All(snapshot.Rows.Where(r => r.Agent != "Picard"), r => Assert.Equal(AgentState.Sleeping, r.State));
    }

    [Fact]
    public void Ask_on_feature_resets_since_after_done_event_with_null_feature_in_same_worktree()
    {
        using var scenario = new PresenceScenario("wt1");
        var firstStart = scenario.Clock.UtcNow;
        scenario.Report("wt1", "Hodor", "started", feature: PresenceScenario.Feature004, placeType: "construction-site");
        scenario.Clock.Advance(TimeSpan.FromMinutes(10));
        scenario.Report("wt1", "Hodor", "done", feature: null, placeType: "construction-site");
        scenario.Clock.Advance(TimeSpan.FromMinutes(10));
        var secondStart = scenario.Clock.UtcNow;
        scenario.Report("wt1", "Hodor", "progress", feature: PresenceScenario.Feature004, placeType: "construction-site");

        var answer = scenario.Calculator().Ask(OnWhat.Feature, PresenceScenario.Feature004);

        var row = Assert.Single(answer.Rows);
        Assert.Equal(secondStart, row.Since);
        Assert.NotEqual(firstStart, row.Since);
    }
}
