using MarsTown.Carol.Tests.Doubles;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Carol.Tests.Scenarios;

/// <summary>
/// Pins the parts of Carol's code written more than once before they are merged: the beacon's name lists, the
/// approval's override list, the ticker lines of an approved list and a list's id.
/// </summary>
public sealed class CarolDuplicatePinTests : IDisposable
{
    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();
    private readonly CarolDouble carol;

    public CarolDuplicatePinTests()
    {
        carol = new CarolDouble(repo, clock);
        repo.AddWorktree("stale", "stale-b");
        FixtureRepo.Git(repo.MainPath, "branch", "old-x");
    }

    public void Dispose() => repo.Dispose();

    [Fact]
    public void The_beacon_fields_write_each_name_list_as_a_json_array_of_strings_in_order()
    {
        var beacon = new CarolBeacon(CarolBeacon.ApprovedWaiting, 2, ["Wright", "Hodor"], false, ["old-x", "stale"]);

        var fields = new System.Text.Json.Nodes.JsonObject([.. beacon.Fields().Select(f => new KeyValuePair<string, System.Text.Json.Nodes.JsonNode?>(f.Key, f.Value?.DeepClone()))]);

        JsonAssert.Equal(
            """{"place":"colony-center","state":"approved_waiting","remove_count":2,"waiting_for":["Wright","Hodor"],"approvable":false,"rest_rule_overrides":["old-x","stale"]}""",
            fields);
    }

    [Fact]
    public void The_beacon_fields_write_empty_name_lists_as_empty_arrays()
    {
        var beacon = new CarolBeacon(ListState.AwaitingApproval, 1, [], true, []);

        Assert.Equal(("[]", "[]"), (beacon.Fields().Single(f => f.Key == "waiting_for").Value!.ToJsonString(), beacon.Fields().Single(f => f.Key == "rest_rule_overrides").Value!.ToJsonString()));
    }

    [Fact]
    public void A_confirmed_approval_stores_the_overridden_names_as_an_array_of_strings()
    {
        carol.MakeList();
        clock.Advance(TimeSpan.FromHours(1));
        var listId = carol.MakeList();

        Assert.Equal(ApprovalOutcome.Recorded, ApprovalService.Approve(repo.MainPath, carol.Store, "commander", listId, true).Outcome);

        var detail = Assert.Single(carol.Store.History(new HistoryFilter { Agent = CarolEvents.Commander }).Rows)["detail"]!;
        Assert.Equal("""["stale","old-x"]""", detail["overrides_rest_rule"]!.ToJsonString());
    }

    [Fact]
    public void An_approved_list_with_nobody_working_has_exactly_the_approved_line()
    {
        ApproveList();

        Assert.Equal(["The developer approved Carol's list"], View().Ticker);
    }

    [Fact]
    public void An_approved_list_with_agents_working_has_the_approved_line_then_who_carol_waits_for()
    {
        ApproveList();
        Report("Wright");
        Report("Hodor");

        Assert.Equal(["The developer approved Carol's list", "Carol is waiting for Hodor, Wright"], View().Ticker);
    }

    [Fact]
    public void A_recorded_approval_says_the_developer_approved_the_list()
    {
        var listId = carol.MakeList();

        var result = ApprovalService.Approve(repo.MainPath, carol.Store, "commander", listId, false);

        Assert.Equal((ApprovalOutcome.Recorded, "The developer approved Carol's list"), (result.Outcome, result.Message));
    }

    [Fact]
    public void A_stale_list_has_exactly_the_out_of_date_ticker_line_and_its_approval_says_the_same()
    {
        var listId = carol.MakeList();
        FixtureRepo.Git(repo.MainPath, "branch", "new-z");

        var result = ApprovalService.Approve(repo.MainPath, carol.Store, "commander", listId, false);

        Assert.Equal(["Carol's list is out of date: a fresh list is needed"], View().Ticker);
        Assert.Equal((ApprovalOutcome.Stale, "Carol's list is out of date: a fresh list is needed"), (result.Outcome, result.Message));
    }

    [Fact]
    public void Each_list_approval_and_sweep_has_the_event_id_of_its_report()
    {
        var first = carol.MakeList();
        clock.Advance(TimeSpan.FromHours(49));
        var second = carol.MakeList();
        Assert.Equal(ApprovalOutcome.Recorded, ApprovalService.Approve(repo.MainPath, carol.Store, "commander", second, false).Outcome);
        var approval = carol.Store.History(new HistoryFilter { Agent = CarolEvents.Commander }).Rows.Single()["event_id"]!.GetValue<long>();
        var sweep = carol.StartSweep(second);

        var history = CarolEvents.History(carol.Store);

        Assert.Equal([first, second], CarolEvents.Lists(carol.Store).Select(l => l.Id));
        Assert.Equal([first, second], history.Lists.Select(l => l.Id));
        Assert.Equal([(approval, second)], history.Approvals.Select(a => (a.EventId, a.ListId)));
        Assert.Equal([(sweep, second)], history.Sweeps.Select(s => (s.EventId, s.ListId)));
    }

    private void ApproveList()
    {
        var listId = carol.MakeList();
        Assert.Equal(ApprovalOutcome.Recorded, ApprovalService.Approve(repo.MainPath, carol.Store, "commander", listId, false).Outcome);
    }

    private void Report(string agent)
    {
        var result = new ColonyStore(RepositoryLocator.Locate(repo.MainPath), clock).Report(
            $$"""{"template_version":2,"actor":"agent","agent":"{{agent}}","kind":"started","feature":"010-carol-and-trash"}""");
        Assert.IsType<ReportStored>(result);
    }

    private TrashView View() => TrashSection.Build(repo.MainPath, carol.Store, clock);
}
