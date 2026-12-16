using System.Text.Json.Nodes;
using MarsTown.Colony.Model;
using MarsTown.Colony.Tests.Harness;

namespace MarsTown.Colony.Tests.Scenarios;

/// <summary>US4 sc.5-6 and US1 sc.5: the status sync and review flags (FR-014, research R10).</summary>
public sealed class Us4SyncTests
{
    private const string Base = "us4-draft-spec";
    private const string Write = """{"step":"write-file","path":"specs/001-a/spec.md","text":"# Feature Specification: A\r\n\r\n**Status**: Planned (2026-12-16)\r\n\r\nBody.\r\n"}""";
    private const string Sync = """{"step":"sync"}""";

    private sealed record Outcome(IReadOnlyList<SyncResult> Syncs, IReadOnlyList<JsonObject> Reports, ColonyModel Colony);

    /// <summary>Plays the steps, then reads the colony as <c>query colony</c> does (no sync), or as the game opens it.</summary>
    private static Outcome Play(bool open, params string[] steps) => Play(open, real: false, steps);

    private static Outcome Play(bool open, bool real, params string[] steps)
    {
        var scenario = ScenarioRunner.Load(Base);
        if (real)
        {
            scenario["fixture"]!["store"] = "real";
        }

        foreach (var step in steps)
        {
            scenario["script"]!.AsArray().Add(JsonNode.Parse(step));
        }

        Outcome? outcome = null;
        var result = ScenarioRunner.Check(Base, scenario, context =>
        {
            var colony = open
                ? ColonyOpener.Open(context.Folder, context.Reader, context.Writer, context.Clock)
                : ColonyOpener.Open(context.Folder, context.Reader);
            outcome = new Outcome([.. context.Syncs], real ? [] : context.Store.Reports, colony);
            return "{}";
        });
        Assert.True(result.Passed, result.Message);
        return outcome!;
    }

    private static JsonObject Detail(JsonObject report) => report["detail"]!.AsObject();

    [Fact]
    public void A_status_line_changed_outside_the_game_is_synced_and_flagged_with_its_committed_author()
    {
        var outcome = Play(false, Sync, Write, """{"step":"commit","message":"plan it","author":"Someone"}""", Sync);

        var feature = Assert.Single(outcome.Colony.Features);
        Assert.Equal(("Planned", true), (feature.Status, feature.StatusSynced));
        Assert.Equal([new ReviewFlag("001-a", "Draft", "Planned", "Someone")], outcome.Colony.ReviewFlags);
        Assert.Equal(new SyncResult([new SyncedSpec("001-a", "Planned", true)], 0), outcome.Syncs[1]);
        var change = outcome.Reports[^1];
        JsonAssertions.Equal(
            """{"template_version":1,"actor":"watney","agent":"StatusSync","kind":"spec_status","feature":"001-a","detail":{"status":"Planned","from":"Draft","changed_by":"Someone","changed_at":"2026-12-16T10:00:00.000Z"},"recorded_at":"2026-12-16T10:00:00.000Z"}""",
            change);
    }

    [Fact]
    public void Through_the_real_store_the_flag_and_the_synced_status_are_the_same()
    {
        var outcome = Play(false, real: true, Sync, Write, """{"step":"commit","message":"plan it","author":"Someone"}""", Sync);

        Assert.Equal([new ReviewFlag("001-a", "Draft", "Planned", "Someone")], outcome.Colony.ReviewFlags);
        Assert.Equal(("Planned", true), (outcome.Colony.Features[0].Status, outcome.Colony.Features[0].StatusSynced));
    }

    [Fact]
    public void Through_the_real_store_a_commander_decision_clears_the_flag()
    {
        var outcome = Play(false, real: true, Sync, Write, Sync, """{"step":"act","action":"mark-planned","actor":"commander","feature":"001-a"}""");

        Assert.Empty(outcome.Colony.ReviewFlags);
    }

    [Fact]
    public void An_uncommitted_change_is_flagged_as_uncommitted()
    {
        var outcome = Play(false, Sync, Write, Sync);

        Assert.Equal([new ReviewFlag("001-a", "Draft", "Planned", "uncommitted")], outcome.Colony.ReviewFlags);
    }

    [Fact]
    public void The_first_sync_writes_a_baseline_with_the_lines_author_and_no_flag()
    {
        var outcome = Play(false, Sync);

        Assert.Equal(new SyncResult([new SyncedSpec("001-a", "Draft", false)], 0), outcome.Syncs[0]);
        JsonAssertions.Equal(
            """{"template_version":1,"actor":"watney","agent":"StatusSync","kind":"spec_status","feature":"001-a","detail":{"status":"Draft","changed_by":"fixture","changed_at":"2026-12-16T10:00:00.000Z"},"recorded_at":"2026-12-16T10:00:00.000Z"}""",
            Assert.Single(outcome.Reports));
        Assert.Empty(outcome.Colony.ReviewFlags);
        Assert.True(outcome.Colony.Features[0].StatusSynced);
    }

    [Theory]
    [InlineData("agent")]
    [InlineData("watney")]
    [InlineData("commander")]
    public void Any_actor_may_run_the_sync_through_act(string actor)
    {
        var outcome = Play(false, $$"""{"step":"act","action":"sync-status","actor":"{{actor}}"}""");

        Assert.Equal("StatusSync", Assert.Single(outcome.Reports)["agent"]!.GetValue<string>());
        Assert.True(outcome.Colony.Features[0].StatusSynced);
    }

    [Fact]
    public void An_unchanged_status_writes_nothing()
    {
        var outcome = Play(false, Sync, Sync);

        Assert.Equal(new SyncResult([], 1), outcome.Syncs[1]);
        Assert.Single(outcome.Reports);
    }

    [Fact]
    public void Opening_the_folder_runs_the_sync_without_Scrooge_and_leaves_the_copy_equal_to_the_file()
    {
        var outcome = Play(true, Sync, Write);

        Assert.Equal("Planned", Detail(outcome.Reports[^1])["status"]!.GetValue<string>());
        Assert.Equal(("Planned", true), (outcome.Colony.Features[0].Status, outcome.Colony.Features[0].StatusSynced));
        Assert.Single(outcome.Colony.ReviewFlags);
    }

    [Fact]
    public void A_later_commander_decision_clears_the_flag()
    {
        var outcome = Play(false, Sync, Write, Sync, """{"step":"act","action":"mark-planned","actor":"commander","feature":"001-a"}""");

        Assert.Empty(outcome.Colony.ReviewFlags);
        Assert.True(outcome.Colony.Features[0].StatusSynced);
    }

    [Fact]
    public void Query_colony_alone_writes_nothing_and_shows_the_status_out_of_step()
    {
        var outcome = Play(false, Sync, Write);

        Assert.Single(outcome.Reports);
        Assert.Equal(("Planned", false), (outcome.Colony.Features[0].Status, outcome.Colony.Features[0].StatusSynced));
        Assert.Contains(
            new Warning("status-out-of-step", "001-a", "the store's copy is Draft; the spec file says Planned"),
            outcome.Colony.Warnings);
    }

    [Fact]
    public void A_spec_with_no_store_copy_is_out_of_step_while_the_store_exists()
    {
        var outcome = Play(false, """{"step":"report","report":{"actor":"agent","agent":"Hodor","kind":"done"}}""");

        Assert.False(outcome.Colony.Features[0].StatusSynced);
        Assert.Contains(new Warning("status-out-of-step", "001-a", "the store has no copy; the spec file says Draft"), outcome.Colony.Warnings);
    }
}
