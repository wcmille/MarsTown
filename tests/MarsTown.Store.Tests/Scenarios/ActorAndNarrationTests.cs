using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Scenarios;

/// <summary>FR-019 (the actor is recorded with each event) and Watney's narration lines (spec DECIDED assumption).</summary>
public sealed class ActorAndNarrationTests
{
    [Theory]
    [InlineData("commander", "Commander")]
    [InlineData("watney", "Watney")]
    [InlineData("agent", "Hodor")]
    public void Each_actor_is_stored_with_its_event_and_returned(string actor, string agent)
    {
        using var s = new ScenarioScript("W1");

        s.Report("W1", Reports.Make(actor: actor, agent: agent, kind: "decision", feature: "006-colony-center-desk"));

        var row = s.History()["rows"]![0]!;
        Assert.Equal((actor, agent), ((string)row["actor"]!, (string)row["agent"]!));
        using var db = s.OpenDatabase();
        Assert.Equal(actor, DirectSql.Scalar(db, "SELECT actor FROM events;"));
    }

    [Fact]
    public void A_Watney_narration_line_is_stored_and_queryable_and_is_the_latest_for_Watney()
    {
        using var s = new ScenarioScript("W1");
        s.Report("W1", Reports.Make(actor: "watney", agent: "Watney", kind: "narration", message: "Sol 3: the potatoes are doing fine."));

        var history = s.Store("main").History(new HistoryFilter { Agent = "Watney" }).Rows;
        var now = s.Query("main", q => q.AgentsNow())["rows"]!.AsArray();

        var line = Assert.Single(history);
        Assert.Equal(("narration", "Sol 3: the potatoes are doing fine."), ((string)line["kind"]!, (string)line["message"]!));
        Assert.Equal("narration", (string?)Assert.Single(now)!["kind"]);
    }
}
