using System.Text.Json.Nodes;
using MarsTown.Desk.Beacons;
using MarsTown.Desk.Tests.Harness;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Desk.Tests.Scenarios;

/// <summary>T017, US2: mark a spec Planned and move it back to Draft (FR-003, FR-013, SC-002, research R4, R5).</summary>
public sealed class Us2MarkPlannedTests : IDisposable
{
    private readonly DeskFixture fixture = new();

    public Us2MarkPlannedTests()
    {
        fixture.WriteSpec("003-other", "Draft");
        fixture.Commit("specs");
    }

    public void Dispose() => fixture.Dispose();

    private int DraftCount() =>
        JsonNode.Parse(DeskView.Write(DeskBeacons.Default(), DeskContext.Open(fixture.Folder, fixture.Store)))!["desk"]!["beacons"]!
            .AsArray().Where(b => (string)b!["kind"]! == "draft-spec").Select(b => (int)b!["count"]!).SingleOrDefault();

    private string Status(string id) =>
        File.ReadAllLines(fixture.SpecPath(id)).Single(l => l.StartsWith("**Status**:", StringComparison.Ordinal));

    [Fact]
    public void Sc1_the_commander_marks_a_Draft_spec_Planned_and_nothing_is_committed()
    {
        fixture.WriteSpec("004-map", "Draft");
        fixture.Commit("004");
        var head = fixture.Git("rev-parse", "HEAD");
        var before = DraftCount();

        var result = fixture.Actions().MarkPlanned(DeskActor.Commander, "004-map", confirmed: true);

        Assert.Equal(DeskResult.Done, result.Status);
        Assert.Equal("Commander", result.Source);
        Assert.Equal("Commander marked 004-map Planned", result.Ticker);
        Assert.Equal("**Status**: Planned (2026-12-16)", Status("004-map"));
        Assert.Equal(before - 1, DraftCount());
        var stored = Assert.Single(fixture.Events());
        Assert.Equal("spec_status", (string)stored["kind"]!);
        Assert.Equal("commander", (string)stored["detail"]!["changed_by"]!);
        Assert.Equal(head, fixture.Git("rev-parse", "HEAD"));
        Assert.Equal(string.Empty, fixture.Git("diff", "--cached", "--name-only"));
        Assert.Equal("M specs/004-map/spec.md", fixture.Git("status", "--porcelain"));
    }

    [Fact]
    public void Without_confirmation_nothing_changes_and_the_result_names_the_spec()
    {
        var text = fixture.WriteSpec("004-map", "Draft");

        var result = fixture.Actions().MarkPlanned(DeskActor.Commander, "004-map", confirmed: false);

        Assert.Equal(DeskResult.NeedsConfirmation, result.Status);
        Assert.Contains("004-map", result.Reason, StringComparison.Ordinal);
        Assert.Equal(text, File.ReadAllText(fixture.SpecPath("004-map")));
        Assert.Empty(fixture.Events());
    }

    [Theory]
    [InlineData("Planned (2026-12-15)")]
    [InlineData("In progress (2026-12-16)")]
    public void Sc2_an_already_Planned_spec_is_unchanged_and_the_ticker_says_so(string status)
    {
        var text = fixture.WriteSpec("004-map", status);

        var result = fixture.Actions().MarkPlanned(DeskActor.Commander, "004-map", confirmed: true);

        Assert.Equal(DeskResult.Unchanged, result.Status);
        Assert.Equal("004-map was already Planned", result.Ticker);
        Assert.Equal(text, File.ReadAllText(fixture.SpecPath("004-map")));
        Assert.Empty(fixture.Events());
    }

    [Fact]
    public void Sc3_a_missing_spec_is_rejected_with_a_reason_and_nothing_changes()
    {
        var result = fixture.Actions().MarkPlanned(DeskActor.Commander, "004", confirmed: true);

        Assert.Equal(DeskResult.Rejected, result.Status);
        Assert.Equal("spec 004 does not exist", result.Reason);
        Assert.Empty(fixture.Events());
    }

    [Fact]
    public void A_spec_with_no_status_line_is_rejected_and_the_game_does_not_add_one()
    {
        var text = fixture.WriteSpec("004-map", null);

        var result = fixture.Actions().MarkPlanned(DeskActor.Commander, "004-map", confirmed: true);

        Assert.Equal(DeskResult.Rejected, result.Status);
        Assert.Equal("specs/004-map/spec.md has no **Status**: line", result.Reason);
        Assert.Equal(text, File.ReadAllText(fixture.SpecPath("004-map")));
        Assert.Empty(fixture.Events());
    }

    [Fact]
    public void Sc4_back_to_Draft_needs_confirmation_then_edits_the_line_and_records_the_decision()
    {
        var text = fixture.WriteSpec("004-map", "Planned (2026-12-15)");
        var before = DraftCount();
        var desk = fixture.Actions();

        var asked = desk.BackToDraft(DeskActor.Commander, "004-map", confirmed: false);

        Assert.Equal(DeskResult.NeedsConfirmation, asked.Status);
        Assert.Contains("004-map", asked.Reason, StringComparison.Ordinal);
        Assert.Equal(text, File.ReadAllText(fixture.SpecPath("004-map")));
        Assert.Empty(fixture.Events());

        var done = desk.BackToDraft(DeskActor.Commander, "004-map", confirmed: true);

        Assert.Equal(DeskResult.Done, done.Status);
        Assert.Equal("Commander moved 004-map back to Draft", done.Ticker);
        Assert.Equal("**Status**: Draft", Status("004-map"));
        Assert.Equal(before + 1, DraftCount());
        var events = fixture.Events();
        Assert.Equal(["spec_status", "decision"], events.Select(e => (string)e["kind"]!));
        Assert.Equal("Draft", (string)events[0]["detail"]!["status"]!);
        JsonAssert.Equal("""{"choice":"back_to_draft","subject":"004-map"}""", events[1]["detail"]);
        Assert.Equal("commander", (string)events[1]["actor"]!);
    }

    [Fact]
    public void Back_to_Draft_of_a_Draft_spec_is_unchanged()
    {
        fixture.WriteSpec("004-map", "Draft");

        var result = fixture.Actions().BackToDraft(DeskActor.Commander, "004-map", confirmed: true);

        Assert.Equal(DeskResult.Unchanged, result.Status);
        Assert.Equal("004-map was already Draft", result.Ticker);
        Assert.Empty(fixture.Events());
    }

    [Theory]
    [InlineData("Hodor")]
    [InlineData("Watney")]
    public void Sc5_agents_and_Watney_moving_back_to_Draft_are_refused(string who)
    {
        var text = fixture.WriteSpec("004-map", "Planned (2026-12-15)");
        var actor = who == "Watney" ? DeskActor.Watney : DeskActor.Agent(who);

        var result = fixture.Actions().BackToDraft(actor, "004-map", confirmed: true);

        Assert.Equal(DeskResult.Refused, result.Status);
        Assert.Equal(text, File.ReadAllText(fixture.SpecPath("004-map")));
    }
}
