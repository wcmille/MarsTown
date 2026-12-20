namespace MarsTown.Scene.Tests.Scenarios;

/// <summary>Spec 004 User Story 5: follow events in the ticker (FR-010, FR-011; data-model.md TickerLine).</summary>
public class Us5TickerTests
{
    private static IReadOnlyList<TickerLine> FixtureLines() => Ticker.Lines(Ticker.Read(Fixture.Text("events.json")));

    [Fact]
    public void Sc1_a_started_report_names_the_agent_and_the_feature()
    {
        Assert.Equal(new TickerLine("Hodor", "2026-12-16T10:00:00.000Z", "Hodor started work on feature 004", false), FixtureLines()[0]);
    }

    [Fact]
    public void Sc2_a_refused_action_shows_Watney_declining_and_names_the_action_and_who_asked()
    {
        Assert.Contains(new TickerLine("Watney", "2026-12-16T10:02:00.000Z", "Watney declined: mark spec 004 Planned, asked by Hodor", false), FixtureLines());
    }

    [Fact]
    public void Sc3_an_action_of_the_developer_comes_from_the_commander()
    {
        Assert.Contains(new TickerLine("commander", "2026-12-16T10:01:00.000Z", "commander changed a spec status on feature 005", false), FixtureLines());
    }

    [Fact]
    public void Sc4_a_Watney_narration_replaces_the_line_of_the_event_it_names()
    {
        var lines = FixtureLines();

        Assert.DoesNotContain(lines, l => l.Text.Contains("found a bug", StringComparison.Ordinal));
        Assert.Contains(new TickerLine("Watney", "2026-12-16T10:04:00.000Z", "Floyd caught a bug in the store.", true), lines);
    }

    [Fact]
    public void Sc4_a_narration_naming_no_event_is_its_own_line_and_its_text_is_never_interpreted()
    {
        Assert.Contains(new TickerLine("Watney", "2026-12-16T10:03:00.000Z", "Sol 12. {who} keeps building.", true), FixtureLines());
    }

    [Fact]
    public void Lines_are_oldest_first_by_event_id()
    {
        Assert.Equal(
            ["2026-12-16T10:00:00.000Z", "2026-12-16T10:01:00.000Z", "2026-12-16T10:02:00.000Z", "2026-12-16T10:03:00.000Z", "2026-12-16T10:04:00.000Z"],
            FixtureLines().Select(l => l.Time));
    }

    [Theory]
    [InlineData("started", "Hodor started work on feature 004")]
    [InlineData("progress", "Hodor reported progress on feature 004")]
    [InlineData("done", "Hodor finished work on feature 004")]
    [InlineData("question", "Hodor asked a question on feature 004")]
    [InlineData("bug_found", "Hodor found a bug on feature 004")]
    [InlineData("decision", "Hodor recorded a decision on feature 004")]
    [InlineData("spec_status", "Hodor changed a spec status on feature 004")]
    [InlineData("test_result", "Hodor reported test results on feature 004")]
    [InlineData("alien_closed", "Hodor closed a lost alien on feature 004")]
    [InlineData("something_new", "Hodor reported something_new on feature 004")]
    public void Each_kind_has_its_template(string kind, string text) => Template(kind, text);

    [Theory]
    [InlineData("test_result", "commander reported test results")]
    [InlineData("alien_closed", "commander closed a lost alien")]
    public void The_games_test_run_and_its_lost_alien_closes_come_from_the_commander(string kind, string text)
    {
        // 009 T026: Start new day writes these as actor commander, agent MarsTown; the text is a fixed verb, never the report's.
        var line = Assert.Single(Ticker.Lines([new TickerEvent(1, "MarsTown", "commander", kind, null, "t", "Alien 4-0 closed as lost.", null, null, null, null)]));

        Assert.Equal(new TickerLine("commander", "t", text, false), line);
    }

    private static void Template(string kind, string text)
    {
        var line = Assert.Single(Ticker.Lines([new TickerEvent(1, "Hodor", "Hodor", kind, "004", "t", null, null, null, null, null)]));

        Assert.Equal(text, line.Text);
        Assert.Equal("Hodor", line.Source);
    }

    [Fact]
    public void A_report_with_no_feature_leaves_the_feature_out()
    {
        var line = Assert.Single(Ticker.Lines([new TickerEvent(1, "Hodor", "Hodor", "progress", null, "t", null, null, null, null, null)]));

        Assert.Equal("Hodor reported progress", line.Text);
    }

    [Fact]
    public void Only_the_last_fifty_lines_are_kept()
    {
        var events = Enumerable.Range(1, 60).Select(i => new TickerEvent(i, "Hodor", "Hodor", "progress", null, i.ToString("000", System.Globalization.CultureInfo.InvariantCulture), null, null, null, null, null)).ToList();

        var lines = Ticker.Lines(events);

        Assert.Equal(50, lines.Count);
        Assert.Equal("011", lines[0].Time);
        Assert.Equal("060", lines[^1].Time);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("{ not json")]
    [InlineData("{}")]
    [InlineData("[ 1, \"x\" ]")]
    public void Missing_or_broken_history_gives_no_events(string? json)
    {
        Assert.Empty(Ticker.Read(json));
    }

    [Fact]
    public void A_bare_array_of_rows_is_read_too()
    {
        var events = Ticker.Read("""[ { "id": 1, "agent": "Floyd", "kind": "done", "feature": "009", "recorded_at": "t" } ]""");

        Assert.Equal("Floyd finished work on feature 009", Assert.Single(Ticker.Lines(events)).Text);
    }

    [Fact]
    public void Rows_from_the_real_store_name_their_id_event_id()
    {
        var events = Ticker.Read("""
            [ { "event_id": 2, "agent": "Floyd", "actor": "Floyd", "kind": "done", "feature": "009", "recorded_at": "b" },
              { "event_id": 1, "agent": "Hodor", "actor": "Hodor", "kind": "started", "feature": "004", "recorded_at": "a" },
              { "event_id": 3, "agent": "Watney", "actor": "watney", "kind": "narration", "recorded_at": "c", "message": "Floyd is done.", "detail": { "replaces_event_id": 2 } } ]
            """);

        Assert.Equal(
            [new TickerLine("Hodor", "a", "Hodor started work on feature 004", false), new TickerLine("Watney", "b", "Floyd is done.", true)],
            Ticker.Lines(events));
    }

    [Fact]
    public void Warnings_and_an_empty_colony_reach_the_ticker_from_Watney()
    {
        var view = ColonyView.Empty with { Warnings = [new WarningView("agent-name-missing", ".claude/agents/broken.md", "The agent file has no name.")] };

        var lines = Ticker.Compose(view, []);

        Assert.Equal(
            [
                new TickerLine("Watney", "", "The agent file has no name.", true),
                new TickerLine("Watney", "", SceneBuilder.EmptyColonyBanner, true),
            ],
            lines);
    }

    [Fact]
    public void Self_or_mutual_narration_replacements_are_not_dropped()
    {
        var self = new TickerEvent(1, "Watney", "watney", "narration", null, "a", "self note", 1, null, null, null);
        var mutualA = new TickerEvent(2, "Watney", "watney", "narration", null, "b", "note A", 3, null, null, null);
        var mutualB = new TickerEvent(3, "Watney", "watney", "narration", null, "c", "note B", 2, null, null, null);

        var lines = Ticker.Lines([self, mutualA, mutualB]);

        Assert.Equal(3, lines.Count);
        Assert.Contains(lines, l => l.Text == "self note");
        Assert.Contains(lines, l => l.Text == "note A");
        Assert.Contains(lines, l => l.Text == "note B");
    }
}
