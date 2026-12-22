using MarsTown.Presence;

namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>017 T007: created at the colony center, then a walk to the place (FR-002, FR-004, FR-015).</summary>
public sealed class AnonymousArrivalTests
{
    private const string F004 = PresenceScenario.Feature004;
    private const string Building = "construction-site:004-map-ui-shell";
    private static readonly PresenceSettings Settings = new(PresenceSettings.DefaultExpiry, PresenceSettings.DefaultWalk);

    private static PresenceRow? Row(DateTimeOffset now, params StoredReport[] reports) =>
        new AnonymousRules(Settings, new FakePlaceDirectory(), now).Row(AnonymousPlaceTests.Group(reports));

    [Fact]
    public void The_first_report_with_a_place_walks_from_the_colony_center_to_it_for_the_walking_time()
    {
        var row = Row(Anon.T0, Anon.Report(feature: F004));

        Assert.Equal(AgentState.Walking, row?.State);
        Assert.Equal(Building, row?.Place);
        Assert.Equal(new Walk("colony-center", Building, Anon.T0, Anon.T0.AddSeconds(10), WalkReason.Arrival), row?.Walk);
        Assert.True(row?.Live);
        Assert.False(row?.InsideBuilding);
    }

    [Fact]
    public void One_second_before_the_walk_ends_it_still_walks_and_at_the_end_it_works()
    {
        Assert.Equal(AgentState.Walking, Row(Anon.T0.AddSeconds(9), Anon.Report(feature: F004))?.State);

        var row = Row(Anon.T0.AddSeconds(10), Anon.Report(feature: F004));
        Assert.Equal(AgentState.Working, row?.State);
        Assert.Null(row?.Walk);
        Assert.Equal(Anon.T0.AddSeconds(10), row?.Since);
    }

    [Fact]
    public void With_no_place_there_is_no_walk_and_it_works_at_the_center_from_its_report()
    {
        var row = Row(Anon.T0, Anon.Report());
        Assert.Equal(AgentState.Working, row?.State);
        Assert.Equal("colony-center", row?.Place);
        Assert.Null(row?.Walk);
        Assert.Equal(Anon.T0, row?.Since);
    }

    [Fact]
    public void A_place_given_only_by_a_later_report_walks_from_the_center_then()
    {
        var later = Anon.T0.AddMinutes(2);
        var row = Row(later.AddSeconds(3), Anon.Report(), Anon.Report(kind: "progress", at: later, feature: F004));
        Assert.Equal(new Walk("colony-center", Building, later, later.AddSeconds(10), WalkReason.Arrival), row?.Walk);
    }

    [Fact]
    public void A_changed_place_walks_from_the_previous_place_US3_4()
    {
        var later = Anon.T0.AddMinutes(2);
        var row = Row(
            later.AddSeconds(5),
            Anon.Report(feature: F004),
            Anon.Report(kind: "progress", at: later, feature: PresenceScenario.Feature005));
        Assert.Equal(new Walk(Building, "construction-site:005-agent-presence", later, later.AddSeconds(10), WalkReason.Arrival), row?.Walk);
    }

    [Fact]
    public void A_different_file_walks_from_its_plot_to_the_new_plot_US2_5()
    {
        var later = Anon.T0.AddMinutes(2);
        var row = Row(later.AddSeconds(5), Anon.Report(file: "src/A.cs"), Anon.Report(kind: "progress", at: later, file: "src/B.cs"));

        Assert.Equal("farm", row?.Walk?.From);
        Assert.Equal("farm", row?.Walk?.To);
        Assert.Equal("src/A.cs", row?.Walk?.FromFile);
        Assert.Equal("src/B.cs", row?.Walk?.ToFile);
        Assert.Equal("src/B.cs", row?.File);
    }

    [Fact]
    public void The_same_place_again_does_not_walk()
    {
        var later = Anon.T0.AddMinutes(2);
        var row = Row(later.AddSeconds(1), Anon.Report(feature: F004), Anon.Report(kind: "progress", at: later, feature: F004));
        Assert.Equal(AgentState.Working, row?.State);
        Assert.Equal(Anon.T0.AddSeconds(10), row?.Since);
    }

    [Fact]
    public void The_row_carries_the_lower_case_name_the_display_name_the_worktree_and_the_instance_id()
    {
        var row = Row(Anon.T0, Anon.Report(name: "Explore", instanceId: "a7"));
        Assert.Equal("explore", row?.Agent);
        Assert.Equal("Explore", row?.Label);
        Assert.Equal("C:/R/W1", row?.WorktreePath);
        Assert.Equal("b1", row?.Branch);
        Assert.Equal("a7", row?.InstanceId);
        Assert.Null(row?.Note);
    }
}
