using MarsTown.Carol.Tests.Doubles;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Carol.Tests.Scenarios;

/// <summary>T030, US4: Carol waits while another agent works; Picard, Carol, Watney and sleepers do not count (FR-010, SC-005).</summary>
public sealed class Us4WaitTests : IDisposable
{
    private readonly FixtureRepo repo = new();
    private readonly TestClock clock = new();
    private readonly CarolDouble carol;

    public Us4WaitTests()
    {
        carol = new CarolDouble(repo, clock);
        repo.AddWorktree("stale", "stale-b");
        FixtureRepo.Git(repo.MainPath, "branch", "old-x");
    }

    public void Dispose() => repo.Dispose();

    [Fact]
    public void Sc1_with_hodor_working_the_approved_beacon_says_carol_waits_for_him_and_no_sweep_exists()
    {
        Report(repo.MainPath, "Hodor", "started");
        ApproveList();

        var view = View();

        Assert.Equal("approved_waiting", view.Beacon!.State);
        Assert.Equal(["Hodor"], view.Beacon.WaitingFor);
        Assert.Contains("Carol is waiting for Hodor", view.Ticker);
        Assert.Empty(carol.Store.History(new HistoryFilter { Agent = CarolEvents.Carol, Kind = "started" }).Rows);
    }

    [Fact]
    public void Sc2_when_hodor_reports_done_or_his_report_expires_carol_may_start()
    {
        Report(repo.MainPath, "Hodor", "started");
        ApproveList();
        clock.Advance(TimeSpan.FromMinutes(31));

        Assert.Equal("approved_ready", View().Beacon!.State);

        Report(repo.MainPath, "Hodor", "progress");
        Assert.Equal("approved_waiting", View().Beacon!.State);

        Report(repo.MainPath, "Hodor", "done");
        Assert.Equal(("approved_ready", 0), (View().Beacon!.State, View().Beacon!.WaitingFor.Count));
    }

    [Fact]
    public void Sc3_with_nobody_working_carol_may_start_at_once()
    {
        ApproveList();

        Assert.Equal("approved_ready", View().Beacon!.State);
    }

    [Fact]
    public void Sc4_picard_carol_watney_and_the_commander_do_not_count_as_working()
    {
        Report(repo.MainPath, "Picard", "started");
        Report(repo.MainPath, "Carol", "progress");
        ApproveList();

        Assert.Equal("approved_ready", View().Beacon!.State);
    }

    [Fact]
    public void An_agent_who_starts_after_the_approval_makes_carol_wait_again_and_every_working_agent_is_named()
    {
        ApproveList();
        Report(repo.MainPath, "Wright", "started");
        Report(repo.MainPath, "Hodor", "started");

        Assert.Equal(["Hodor", "Wright"], View().Beacon!.WaitingFor);
    }

    [Fact]
    public void A_worktree_a_working_agent_reports_from_is_in_use_and_kept()
    {
        Report(repo.PathOf("stale"), "Hodor", "started");

        var stale = View().Items.Single(i => i.Entry.Name == "stale");

        Assert.Equal((ShownItem.NotYetListed, true, "in use by Hodor"), (stale.Class, stale.WillNotSweep, stale.ClassReason));
    }

    [Fact]
    public void A_lowercase_hook_name_that_started_after_an_earlier_Capitalized_done_is_still_working()
    {
        Report(repo.MainPath, "Floyd", "done");
        clock.Advance(TimeSpan.FromMinutes(1));
        Report(repo.MainPath, "floyd", "started");
        ApproveList();

        Assert.Equal("approved_waiting", View().Beacon!.State);
    }

    private void ApproveList()
    {
        var listId = carol.MakeList();
        Assert.Equal(ApprovalOutcome.Recorded, ApprovalService.Approve(repo.MainPath, carol.Store, "commander", listId, false).Outcome);
    }

    private void Report(string worktree, string agent, string kind)
    {
        var result = new ColonyStore(RepositoryLocator.Locate(worktree), clock).Report(
            $$"""{"template_version":2,"actor":"agent","agent":"{{agent}}","kind":"{{kind}}","feature":"010-carol-and-trash"}""");
        Assert.IsType<ReportStored>(result);
    }

    private TrashView View() => TrashSection.Build(repo.MainPath, carol.Store, clock);
}
