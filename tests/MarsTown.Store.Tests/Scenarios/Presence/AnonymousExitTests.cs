using MarsTown.Presence;

namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>017 T008, US5: leave through the colony center and vanish; never sleep, never a house (FR-005).</summary>
public sealed class AnonymousExitTests
{
    private const string F004 = PresenceScenario.Feature004;
    private const string Building = "construction-site:004-map-ui-shell";
    private static readonly PresenceSettings Settings = new(PresenceSettings.DefaultExpiry, PresenceSettings.DefaultWalk);

    private static PresenceRow? Row(DateTimeOffset now, params StoredReport[] reports) =>
        new AnonymousRules(Settings, new FakePlaceDirectory(), now).Row(AnonymousPlaceTests.Group(reports));

    [Fact]
    public void Done_walks_from_the_place_to_the_colony_center_and_then_there_is_no_row_US5_1()
    {
        var done = Anon.T0.AddMinutes(5);
        var reports = new[] { Anon.Report(feature: F004), Anon.Report(kind: "done", at: done) };

        var row = Row(done.AddSeconds(9), reports);
        Assert.Equal(AgentState.Walking, row?.State);
        Assert.Equal(new Walk(Building, "colony-center", done, done.AddSeconds(10), WalkReason.Done), row?.Walk);
        Assert.False(row?.Live);
        Assert.False(row?.AtHouse);

        Assert.Null(Row(done.AddSeconds(10), reports));
    }

    [Fact]
    public void Done_from_a_plot_names_the_plot_file_as_the_start_of_the_walk()
    {
        var done = Anon.T0.AddMinutes(5);
        var row = Row(done, Anon.Report(file: "src/A.cs"), Anon.Report(kind: "done", at: done));
        Assert.Equal("farm", row?.Walk?.From);
        Assert.Equal("src/A.cs", row?.Walk?.FromFile);
    }

    [Fact]
    public void Expiry_walks_to_the_center_with_reason_expiry_and_then_there_is_no_row_US5_2()
    {
        var reports = new[] { Anon.Report(feature: F004) };
        var expired = Anon.T0.AddMinutes(30);

        Assert.Equal(AgentState.Working, Row(expired.AddSeconds(-1), reports)?.State);
        Assert.Equal(new Walk(Building, "colony-center", expired, expired.AddSeconds(10), WalkReason.Expiry), Row(expired, reports)?.Walk);
        Assert.Null(Row(expired.AddSeconds(10), reports));
    }

    [Fact]
    public void At_the_center_done_has_no_walk_and_no_row_US5_3()
    {
        var done = Anon.T0.AddMinutes(5);
        Assert.Null(Row(done, Anon.Report(), Anon.Report(kind: "done", at: done)));
    }

    [Fact]
    public void At_the_center_expiry_has_no_walk_and_no_row()
    {
        Assert.Null(Row(Anon.T0.AddMinutes(30), Anon.Report()));
    }

    [Fact]
    public void A_new_report_after_the_exit_makes_a_new_figure_at_the_center_US5_4()
    {
        var done = Anon.T0.AddMinutes(5);
        var again = done.AddMinutes(1);
        var row = Row(again.AddSeconds(2), Anon.Report(feature: F004), Anon.Report(kind: "done", at: done), Anon.Report(at: again, feature: F004));
        Assert.Equal(new Walk("colony-center", Building, again, again.AddSeconds(10), WalkReason.Arrival), row?.Walk);
    }

    [Fact]
    public void A_report_after_an_expiry_gap_is_a_new_figure_from_the_center()
    {
        var again = Anon.T0.AddMinutes(40);
        var row = Row(again.AddSeconds(2), Anon.Report(feature: F004), Anon.Report(at: again, feature: F004));
        Assert.Equal("colony-center", row?.Walk?.From);
    }

    [Fact]
    public void Reports_long_over_give_no_row_US5_5()
    {
        Assert.Null(Row(Anon.T0.AddHours(2), Anon.Report(feature: F004), Anon.Report(kind: "progress", at: Anon.T0.AddMinutes(1), file: "src/A.cs")));
    }

    [Fact]
    public void A_row_is_never_sleeping_and_never_at_a_house()
    {
        var reports = new[] { Anon.Report(feature: F004), Anon.Report(kind: "done", at: Anon.T0.AddMinutes(1)) };
        for (var s = 0; s < 3600; s += 7)
        {
            var row = Row(Anon.T0.AddSeconds(s), reports);
            Assert.NotEqual(AgentState.Sleeping, row?.State);
            Assert.False(row?.AtHouse ?? false);
        }
    }
}
