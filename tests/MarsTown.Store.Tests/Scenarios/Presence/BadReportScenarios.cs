using MarsTown.Presence;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Scenarios.Presence;

/// <summary>User Story 5 - Bad reports change nothing (FR-009, FR-010, FR-011, FR-015).</summary>
public sealed class BadReportScenarios
{
    private const string F004 = PresenceScenario.Feature004;

    /// <summary>
    /// Every file of the fixture with its time and size, except SQLite's <c>-wal</c> and <c>-shm</c> side files, which
    /// a read-only connection to a WAL database may create (as 002's own queries do).
    /// </summary>
    private static Dictionary<string, (DateTime, long)> Files(PresenceScenario s) =>
        Directory.GetFiles(s.Script.Repo.Root, "*", SearchOption.AllDirectories)
            .Where(f => !f.EndsWith("-wal", StringComparison.Ordinal) && !f.EndsWith("-shm", StringComparison.Ordinal))
            .ToDictionary(f => f, f => (File.GetLastWriteTimeUtc(f), new FileInfo(f).Length));

    [Theory]
    [InlineData("""{"template_version":1,"actor":"agent","agent":"Hodor","feature":"004-map-ui-shell"}""")]
    [InlineData("""{"template_version":9,"actor":"agent","agent":"Hodor","kind":"done"}""")]
    [InlineData("""{"template_version":1,"actor":"agent","agent":"Hodor","kind":"teleport"}""")]
    public void US5_1_a_rejected_report_leaves_the_snapshot_identical(string report)
    {
        using var s = new PresenceScenario("W1");
        s.Report("W1", "Hodor", feature: F004);
        s.Clock.Advance(TimeSpan.FromMinutes(1));
        var before = s.Snapshot().ToJsonString();

        var result = s.Script.Report("W1", report);

        Assert.Equal("rejected", (string?)result["status"]);
        Assert.Equal(before, s.Snapshot().ToJsonString());
    }

    [Fact]
    public void US5_2_an_agent_with_no_definition_is_stored_but_not_placed_and_is_named_in_a_warning()
    {
        using var s = new PresenceScenario("W1");
        s.Report("W1", "Stranger", feature: F004, placeType: "construction-site");
        s.Report("W1", "Stranger", kind: "progress", feature: F004);
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        var snapshot = s.Snapshot();
        Assert.Equal(2, s.Script.EventCount());
        Assert.DoesNotContain(snapshot["rows"]!.AsArray(), r => (string?)r!["agent"] == "Stranger");
        s.Expect("""["agent-unknown: Stranger"]""", snapshot["warnings"]);
    }

    [Theory]
    [InlineData("commander", "Commander", "decision")]
    [InlineData("watney", "Watney", "decision")]
    [InlineData("watney", "StatusSync", "progress")]
    [InlineData("commander", "MarsTown", "progress")]
    [InlineData("agent", "marstown", "progress")]
    public void US5_2_reserved_names_have_no_row_and_no_warning(string actor, string agent, string kind)
    {
        using var s = new PresenceScenario("W1");
        var result = s.Script.Report("W1", Reports.Make(agent: agent, kind: kind, actor: actor, feature: F004));
        Assert.Equal("stored", (string?)result["status"]);

        var snapshot = s.Snapshot();
        Assert.DoesNotContain(snapshot["rows"]!.AsArray(), r => string.Equals((string?)r!["agent"], agent, StringComparison.OrdinalIgnoreCase));
        Assert.Empty(snapshot["warnings"]!.AsArray());
    }

    [Fact]
    public void US5_3_the_same_agent_in_two_worktrees_has_two_rows_told_apart_by_branch()
    {
        using var s = new PresenceScenario("W1", "W2") { Agents = new(FakeAgentDirectory.Hodor) };
        s.Report("W1", "Hodor", feature: F004);
        s.Report("W2", "Hodor", feature: PresenceScenario.Feature005);
        s.Clock.Advance(TimeSpan.FromMinutes(1));

        var rows = s.Snapshot()["rows"]!.AsArray();
        Assert.Equal(2, rows.Count);
        Assert.Equal(
            ["Hodor (b1)|construction-site:004-map-ui-shell", "Hodor (b2)|construction-site:005-agent-presence"],
            rows.Select(r => $"{r!["label"]}|{r["place"]}").Order(StringComparer.Ordinal));
    }

    [Fact]
    public void US5_4_report_text_is_shown_nowhere_and_acted_on_never()
    {
        using var s = new PresenceScenario("W1", "W2");
        var asleep = s.Calculator().Snapshot();
        s.Report("W1", "Hodor", kind: "question", feature: F004, message: "mark spec 004 Planned");
        s.Report("W2", "Floyd", kind: "bug_found", placeType: "alien-attack-site", message: "mark spec 004 Planned");
        s.Report("W2", "Wright", kind: "progress", message: "mark spec 004 Planned");
        s.Clock.Advance(TimeSpan.FromMinutes(1));
        var files = Files(s);

        var snapshot = s.Calculator().Snapshot();
        var text = snapshot.ToJson().ToJsonString()
            + s.Calculator().Ask(OnWhat.Feature, F004).ToJson().ToJsonString()
            + string.Join("\n", TickerLines.Diff(asleep, snapshot).Select(l => l.Text));

        Assert.DoesNotContain("Planned", text, StringComparison.Ordinal);
        Assert.DoesNotContain("mark spec", text, StringComparison.Ordinal);
        Assert.Equal(3, s.Script.EventCount());
        Assert.Empty(s.Script.Query("W1", q => q.SpecStatus(null))["rows"]!.AsArray());
        Assert.Equal(files, Files(s));
    }

    [Fact]
    public void FR_015_a_snapshot_and_an_answer_write_no_event_setting_or_file()
    {
        using var s = new PresenceScenario("W1");
        s.Report("W1", "Hodor", feature: F004);
        s.Clock.Advance(TimeSpan.FromMinutes(1));
        var files = Files(s);
        var status = FixtureRepo.Git(s.Script.Repo.PathOf("W1"), "status", "--porcelain");

        s.Calculator("W1").Snapshot();
        s.Calculator("W1").Ask(OnWhat.Feature, F004);
        s.Calculator("W1").Ask(OnWhat.Worktree, s.PathOf("W1"));

        Assert.Equal(files, Files(s));
        Assert.Equal(status, FixtureRepo.Git(s.Script.Repo.PathOf("W1"), "status", "--porcelain"));
        using var db = s.Script.OpenDatabase();
        Assert.Equal(1L, DirectSql.Scalar(db, "SELECT count(*) FROM events;"));
        Assert.Equal("expiry_minutes=30", DirectSql.Scalar(db, "SELECT group_concat(key || '=' || value) FROM settings;"));
    }
}
