namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>User Story 2 - Silent agents go home. Expiry 30 minutes, walk 10 seconds (FR-005, research R2).</summary>
public sealed class ExpiryScenarios
{
    private const string F004 = PresenceScenario.Feature004;
    private const string Place004 = "construction-site:004-map-ui-shell";

    private static PresenceScenario HodorAt004At10()
    {
        var s = new PresenceScenario("W1") { Agents = new(FakeAgentDirectory.Hodor) };
        s.Report("W1", "Hodor", feature: F004);
        return s;
    }

    [Fact]
    public void US2_1_one_second_before_expiry_Hodor_is_still_working()
    {
        using var s = HodorAt004At10();
        s.Clock.Advance(TimeSpan.FromMinutes(30) - TimeSpan.FromSeconds(1));

        var row = s.Row("Hodor");
        Assert.Equal("working", (string?)row["state"]);
        Assert.Equal(Place004, (string?)row["place"]);
        Assert.True((bool)row["live"]!);
    }

    [Fact]
    public void US2_2_at_expiry_Hodor_walks_home_and_when_the_walk_ends_he_sleeps_in_his_house()
    {
        using var s = HodorAt004At10();
        s.Clock.Advance(TimeSpan.FromMinutes(30));

        s.Expect(
            """
            {"agent":"Hodor","worktree_path":"{W1}","branch":"b1","state":"walking","animation":"walking","place":null,"at_house":true,"inside_building":false,
             "walk":{"from":"construction-site:004-map-ui-shell","to":"house:Hodor","started_at":"2026-12-16T10:30:00.000Z","ends_at":"2026-12-16T10:30:10.000Z","reason":"expiry"},
             "since":"2026-12-16T10:30:00.000Z","live":false,"note":null,"label":"Hodor"}
            """,
            s.Row("Hodor"));

        s.Clock.Advance(TimeSpan.FromSeconds(9.999));
        Assert.Equal("walking", (string?)s.Row("Hodor")["state"]);

        s.Clock.Advance(TimeSpan.FromMilliseconds(1));
        s.Expect(
            """
            {"agent":"Hodor","worktree_path":null,"branch":null,"state":"sleeping","animation":"sleeping","place":null,"at_house":true,"inside_building":false,
             "walk":null,"since":"2026-12-16T10:30:10.000Z","live":false,"note":null,"label":"Hodor"}
            """,
            s.Row("Hodor"));
    }

    [Fact]
    public void US2_2_the_walking_time_is_the_walk_seconds_setting()
    {
        using var s = HodorAt004At10();
        s.SetWalkSeconds("60");
        s.Clock.Advance(TimeSpan.FromMinutes(30) + TimeSpan.FromSeconds(59));

        Assert.Equal("walking", (string?)s.Row("Hodor")["state"]);
        Assert.Equal("2026-12-16T10:31:00.000Z", (string?)s.Row("Hodor")["walk"]!["ends_at"]);
    }

    [Fact]
    public void US2_3_a_new_report_before_expiry_restarts_the_time()
    {
        using var s = HodorAt004At10();
        s.Clock.Advance(TimeSpan.FromMinutes(20));
        s.Report("W1", "Hodor", kind: "progress", feature: F004);
        s.Clock.Advance(TimeSpan.FromMinutes(10));

        var row = s.Row("Hodor");
        Assert.Equal("working", (string?)row["state"]);
        Assert.Equal("2026-12-16T10:00:10.000Z", (string?)row["since"]);

        s.Clock.Advance(TimeSpan.FromMinutes(20) - TimeSpan.FromSeconds(1));
        Assert.Equal("working", (string?)s.Row("Hodor")["state"]);
        s.Clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal("walking", (string?)s.Row("Hodor")["state"]);
    }

    [Fact]
    public void US2_4_an_expired_agent_that_reports_again_walks_from_its_house_to_the_place_and_works()
    {
        using var s = HodorAt004At10();
        s.Clock.Advance(TimeSpan.FromHours(1));
        s.Report("W1", "Hodor", kind: "progress", feature: F004);
        s.Clock.Advance(TimeSpan.FromSeconds(3));

        s.Expect(
            """
            {"agent":"Hodor","worktree_path":"{W1}","branch":"b1","state":"walking","animation":"walking","place":"construction-site:004-map-ui-shell","at_house":false,"inside_building":false,
             "walk":{"from":"house:Hodor","to":"construction-site:004-map-ui-shell","started_at":"2026-12-16T11:00:00.000Z","ends_at":"2026-12-16T11:00:10.000Z","reason":"arrival"},
             "since":"2026-12-16T11:00:00.000Z","live":true,"note":null,"label":"Hodor"}
            """,
            s.Row("Hodor"));

        s.Clock.Advance(TimeSpan.FromSeconds(7));
        var row = s.Row("Hodor");
        Assert.Equal("working", (string?)row["state"]);
        Assert.True((bool)row["inside_building"]!);
        Assert.Equal("2026-12-16T11:00:10.000Z", (string?)row["since"]);
    }

    [Fact]
    public void A_first_report_also_starts_with_the_walk_from_the_house()
    {
        using var s = HodorAt004At10();

        var row = s.Row("Hodor");
        Assert.Equal("walking", (string?)row["state"]);
        Assert.Equal("house:Hodor", (string?)row["walk"]!["from"]);
    }

    [Fact]
    public void A_report_while_walking_home_after_done_walks_back_from_the_house()
    {
        using var s = HodorAt004At10();
        s.Clock.Advance(TimeSpan.FromMinutes(5));
        s.Report("W1", "Hodor", kind: "done", feature: F004);
        s.Clock.Advance(TimeSpan.FromSeconds(5));
        s.Report("W1", "Hodor", feature: F004);

        Assert.Equal("house:Hodor", (string?)s.Row("Hodor")["walk"]!["from"]);
    }

    [Fact]
    public void An_agent_with_an_open_question_also_walks_home_at_expiry()
    {
        using var s = HodorAt004At10();
        s.Report("W1", "Hodor", kind: "question", feature: F004);
        s.Clock.Advance(TimeSpan.FromMinutes(30));

        Assert.Equal("walking", (string?)s.Row("Hodor")["state"]);
    }

    [Fact]
    public void An_agent_working_by_its_house_falls_asleep_there_at_expiry_without_a_walk()
    {
        using var s = new PresenceScenario("W1") { Agents = new(FakeAgentDirectory.Floyd) };
        s.Report("W1", "Floyd", kind: "bug_found");
        s.Clock.Advance(TimeSpan.FromMinutes(30));

        var row = s.Row("Floyd");
        Assert.Equal("sleeping", (string?)row["state"]);
        Assert.Null(row["walk"]);
        Assert.Equal("2026-12-16T10:30:00.000Z", (string?)row["since"]);
    }

    [Fact]
    public void Edge_opening_the_game_after_a_long_time_shows_old_reports_as_asleep()
    {
        using var s = HodorAt004At10();
        s.Clock.Advance(TimeSpan.FromDays(7));

        var row = s.Row("Hodor");
        Assert.Equal("sleeping", (string?)row["state"]);
        Assert.True((bool)row["at_house"]!);
        Assert.False((bool)row["live"]!);
    }

    [Fact]
    public void A_long_stint_stays_at_work_and_its_since_is_the_oldest_report_read()
    {
        using var s = HodorAt004At10();
        for (var i = 0; i < 7; i++)
        {
            s.Clock.Advance(TimeSpan.FromMinutes(25));
            s.Report("W1", "Hodor", kind: "progress", feature: F004);
        }

        s.Clock.Advance(TimeSpan.FromMinutes(1));
        var row = s.Row("Hodor");
        Assert.Equal("working", (string?)row["state"]);
        Assert.Null(row["walk"]);
        Assert.True((bool)row["inside_building"]!);

        // Only reports from twice the expiry plus the walk plus the sleeper window (60 minutes) before now are read
        // (research R3, FR-020): now is 12:56, so 10:55:50 onwards.
        Assert.Equal("2026-12-16T11:15:00.000Z", (string?)row["since"]);
    }
}
