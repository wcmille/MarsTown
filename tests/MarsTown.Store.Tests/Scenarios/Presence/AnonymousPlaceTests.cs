using MarsTown.Presence;

namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>017 T006: where a report puts an anonymous agent (FR-003, FR-010, FR-011, D4).</summary>
public sealed class AnonymousPlaceTests
{
    private const string F004 = PresenceScenario.Feature004;
    private static readonly PresenceSettings Settings = new(PresenceSettings.DefaultExpiry, PresenceSettings.DefaultWalk);

    private static AnonymousRules Rules(DateTimeOffset now) => new(Settings, new FakePlaceDirectory(), now);

    [Fact]
    public void A_usable_file_gives_the_farm_with_the_normalized_file()
    {
        var place = Rules(Anon.T0).PlaceOf(Anon.Report(file: ".\\src\\A.cs"));
        Assert.Equal("farm", place?.Place.Id);
        Assert.Equal("src/A.cs", place?.File);
    }

    [Fact]
    public void A_file_and_a_feature_give_the_farm_US2_3()
    {
        Assert.Equal("farm", Rules(Anon.T0).PlaceOf(Anon.Report(file: "src/A.cs", feature: F004))?.Place.Id);
    }

    [Fact]
    public void A_feature_with_a_building_gives_that_building_US3_1()
    {
        var place = Rules(Anon.T0).PlaceOf(Anon.Report(feature: F004));
        Assert.Equal("construction-site:004-map-ui-shell", place?.Place.Id);
        Assert.Null(place?.File);
    }

    [Theory]
    [InlineData("999-no-such-feature", null)]
    [InlineData(null, "C:\\x\\A.cs")]
    [InlineData("999-no-such-feature", "../outside.cs")]
    [InlineData(null, null)]
    public void A_feature_with_no_building_a_file_outside_and_neither_give_no_place_US3_3_US4(string? feature, string? file)
    {
        Assert.Null(Rules(Anon.T0).PlaceOf(Anon.Report(feature: feature, file: file)));
    }

    [Fact]
    public void A_file_outside_the_repository_falls_to_the_feature_US2_4()
    {
        Assert.Equal("construction-site:004-map-ui-shell", Rules(Anon.T0).PlaceOf(Anon.Report(file: "/etc/passwd", feature: F004))?.Place.Id);
    }

    [Fact]
    public void The_agent_stays_at_its_last_known_place_when_a_later_report_names_none_US4_3_D4()
    {
        var reports = new[]
        {
            Anon.Report(feature: F004),
            Anon.Report(kind: "progress", at: Anon.T0.AddMinutes(1)),
            Anon.Report(kind: "progress", at: Anon.T0.AddMinutes(2), feature: "999-no-such-feature"),
        };
        var row = Rules(Anon.T0.AddMinutes(3)).Row(Group(reports));
        Assert.Equal("construction-site:004-map-ui-shell", row?.Place);
        Assert.Equal(AgentState.Working, row?.State);
    }

    [Fact]
    public void With_no_place_ever_it_works_at_the_colony_center_US4_1()
    {
        var row = Rules(Anon.T0.AddMinutes(1)).Row(Group([Anon.Report()]));
        Assert.Equal("colony-center", row?.Place);
        Assert.Equal(AgentState.Working, row?.State);
        Assert.Null(row?.Walk);
        Assert.False(row?.InsideBuilding);
    }

    [Fact]
    public void At_a_building_it_is_inside_as_a_named_agent_at_work_US3_1()
    {
        var row = Rules(Anon.T0.AddMinutes(1)).Row(Group([Anon.Report(feature: F004)]));
        Assert.True(row?.InsideBuilding);
        Assert.False(row?.AtHouse);
        Assert.True(row?.Anonymous);
    }

    [Fact]
    public void At_the_farm_the_row_carries_the_file()
    {
        var row = Rules(Anon.T0.AddMinutes(1)).Row(Group([Anon.Report(file: "src/A.cs")]));
        Assert.Equal("farm", row?.Place);
        Assert.Equal("src/A.cs", row?.File);
    }

    internal static AnonymousGroup Group(IReadOnlyList<StoredReport> reports) => Assert.Single(AnonymousAgents.Groups(reports));
}
