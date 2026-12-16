using System.Text.Json.Nodes;
using MarsTown.Desk.Beacons;
using MarsTown.Desk.Tests.Harness;

namespace MarsTown.Desk.Tests.Scenarios;

/// <summary>T021, US5: approve, reject or defer a merge without merging (FR-004, FR-008, SC-004, research R3).</summary>
public sealed class Us5MergeTests : IDisposable
{
    private const string Branch = "hodor/004-map";
    private readonly DeskFixture fixture = new();
    private readonly long request;

    public Us5MergeTests()
    {
        fixture.Git("branch", Branch);
        request = fixture.MergeRequest(Branch);
    }

    public void Dispose() => fixture.Dispose();

    private JsonNode? MergeBeacon() =>
        JsonNode.Parse(DeskView.Write(DeskBeacons.Default(), DeskContext.Open(fixture.Folder, fixture.Store)))!["desk"]!["beacons"]!
            .AsArray().SingleOrDefault(b => (string)b!["kind"]! == "merge");

    private List<JsonObject> Choices() => [.. fixture.Events().Where(e => (string)e["kind"]! == "decision")];

    /// <summary>Every ref and its tip, HEAD, and the number of reflog entries: what a commit, merge or push would change.</summary>
    private string GitState() =>
        string.Join("\n", fixture.Git("for-each-ref", "--format=%(refname) %(objectname)"), fixture.Git("rev-parse", "HEAD"), fixture.Git("reflog", "--all").Split('\n').Length);

    [Fact]
    public void Sc1_and_sc2_approval_records_who_what_when_and_which_and_the_repository_is_unchanged()
    {
        var before = GitState();
        var desk = fixture.Actions();

        var asked = desk.ApproveMerge(DeskActor.Commander, request, null, confirmed: false);

        Assert.Equal(DeskResult.NeedsConfirmation, asked.Status);
        Assert.Contains(Branch, asked.Reason, StringComparison.Ordinal);
        Assert.Empty(Choices());

        fixture.Clock.Advance(TimeSpan.FromMinutes(5));
        var done = desk.ApproveMerge(DeskActor.Commander, request, null, confirmed: true);

        Assert.Equal(DeskResult.Done, done.Status);
        var decision = Assert.Single(Choices());
        Assert.Equal("commander", (string)decision["actor"]!);
        Assert.Equal("2026-12-16T10:05:00.000Z", (string)decision["recorded_at"]!);
        Assert.Equal("approve", (string)decision["detail"]!["choice"]!);
        Assert.Equal(request, decision["detail"]!["request_id"]!.GetValue<long>());
        Assert.Equal(done.EventId, decision["event_id"]!.GetValue<long>());
        Assert.Null(MergeBeacon());
        Assert.Equal(before, GitState());
    }

    [Fact]
    public void Sc3_rejection_clears_the_item_and_Picard_sees_the_reason()
    {
        var result = fixture.Actions().RejectMerge(DeskActor.Commander, request, "tests are red", confirmed: true);

        Assert.Equal(DeskResult.Done, result.Status);
        Assert.Null(MergeBeacon());
        var pending = Assert.Single(fixture.Store.PendingActions().Rows);
        Assert.Equal("reject", (string)pending["detail"]!["choice"]!);
        Assert.Equal("tests are red", (string)pending["message"]!);
    }

    [Fact]
    public void Sc4_defer_is_not_actionable_the_item_stays_deferred_and_a_later_approval_works()
    {
        var desk = fixture.Actions();

        Assert.Equal(DeskResult.Done, desk.DeferMerge(DeskActor.Commander, request, null, confirmed: true).Status);

        Assert.True((bool)MergeBeacon()!["items"]![0]!["deferred"]!);
        Assert.Empty(fixture.Store.PendingActions().Rows);
        Assert.False(fixture.Store.Decisions().Rows.Single()["actionable"]!.GetValue<bool>());
        Assert.Equal(DeskResult.Done, desk.ApproveMerge(DeskActor.Commander, request, null, confirmed: true).Status);
        Assert.Null(MergeBeacon());
    }

    [Fact]
    public void Sc5_Picard_receives_the_approval_reports_it_acted_and_it_does_not_return()
    {
        var decision = fixture.Actions().ApproveMerge(DeskActor.Commander, request, null, confirmed: true).EventId!.Value;

        var pending = Assert.Single(fixture.Store.PendingActions().Rows);
        Assert.Equal(decision, pending["event_id"]!.GetValue<long>());
        fixture.Report(new JsonObject
        {
            ["template_version"] = 2,
            ["actor"] = "agent",
            ["agent"] = "Picard",
            ["kind"] = "decision_acted",
            ["detail"] = new JsonObject { ["decision_id"] = decision },
        });

        Assert.Empty(fixture.Store.PendingActions().Rows);
        Assert.True(fixture.Store.Decisions().Rows.Single()["acted_on"]!.GetValue<bool>());
        Assert.Null(MergeBeacon());
    }

    [Theory]
    [InlineData("approve")]
    [InlineData("reject")]
    [InlineData("defer")]
    public void Sc6_an_agent_is_refused_and_no_decision_is_recorded(string choice)
    {
        var hodor = DeskActor.Agent("Hodor");
        var desk = fixture.Actions();

        var result = choice switch
        {
            "approve" => desk.ApproveMerge(hodor, request, null, confirmed: true),
            "reject" => desk.RejectMerge(hodor, request, null, confirmed: true),
            _ => desk.DeferMerge(hodor, request, null, confirmed: true),
        };

        Assert.Equal(DeskResult.Refused, result.Status);
        Assert.DoesNotContain(Choices(), c => c["detail"]?["choice"] is not null);
        Assert.NotNull(MergeBeacon());
    }

    [Fact]
    public void Sc7_the_ticker_names_the_commander_for_each_choice()
    {
        var desk = fixture.Actions();
        var other = fixture.MergeRequest("hodor/005-presence");
        var third = fixture.MergeRequest("hodor/006-desk");

        var lines = new[]
        {
            desk.DeferMerge(DeskActor.Commander, request, null, confirmed: true),
            desk.ApproveMerge(DeskActor.Commander, request, null, confirmed: true),
            desk.RejectMerge(DeskActor.Commander, other, "not yet", confirmed: true),
            desk.DeferMerge(DeskActor.Commander, third, null, confirmed: true),
        };

        Assert.All(lines, l => Assert.Equal("Commander", l.Source));
        Assert.Equal(
            [$"Commander deferred {Branch}", $"Commander approved merging {Branch}", "Commander rejected hodor/005-presence", "Commander deferred hodor/006-desk"],
            lines.Select(l => l.Ticker));
    }

    [Fact]
    public void A_second_choice_on_a_decided_item_is_rejected_as_already_handled()
    {
        var desk = fixture.Actions();
        desk.ApproveMerge(DeskActor.Commander, request, null, confirmed: true);

        var result = desk.RejectMerge(DeskActor.Commander, request, "too late", confirmed: true);

        Assert.Equal(DeskResult.Rejected, result.Status);
        Assert.Equal($"merge request {request} is already handled", result.Reason);
        Assert.Single(Choices());
    }

    [Fact]
    public void An_unknown_request_is_rejected()
    {
        var result = fixture.Actions().ApproveMerge(DeskActor.Commander, 99, null, confirmed: true);

        Assert.Equal(DeskResult.Rejected, result.Status);
        Assert.Equal("merge request 99 is unknown", result.Reason);
        Assert.Empty(Choices());
    }

    [Fact]
    public void A_branch_name_that_reads_like_a_command_is_text_only()
    {
        var before = GitState();
        var odd = fixture.MergeRequest("main; rm -rf .");

        var items = MergeBeacon()!["items"]!.AsArray();
        Assert.Contains(items, i => (string)i!["subject"]! == "main; rm -rf .");
        fixture.Actions().ApproveMerge(DeskActor.Commander, odd, null, confirmed: true);

        Assert.Equal(before, GitState());
        Assert.True(Directory.Exists(Path.Combine(fixture.Folder, "specs")));
    }

    [Fact]
    public void The_desk_library_never_starts_a_process()
    {
        var source = Path.Combine(RepositoryRoot(), "src", "MarsTown.Desk");

        var offenders = Directory.EnumerateFiles(source, "*.cs", SearchOption.AllDirectories)
            .Where(f => File.ReadAllText(f).Contains("Process", StringComparison.Ordinal))
            .ToList();

        Assert.Empty(offenders);
    }

    private static string RepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "MarsTown.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("MarsTown.sln not found above the test output");
    }
}
