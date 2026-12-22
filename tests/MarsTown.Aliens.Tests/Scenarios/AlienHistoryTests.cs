using MarsTown.Aliens.Tests.Harness;
using MarsTown.Store;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Aliens.Tests.Scenarios;

/// <summary>T023: the alien history through the real store and the reader (US4, FR-008).</summary>
public sealed class AlienHistoryTests : IDisposable
{
    private readonly AlienStore s = new();

    public void Dispose() => s.Dispose();

    private AlienColony Colony() => AlienProjector.Project(StoreEventReader.Read(s.Store()));

    private string Time(long id) => s.Store().History(new HistoryFilter()).Rows.Single(r => r["event_id"]!.GetValue<long>() == id)["recorded_at"]!.GetValue<string>();

    [Fact]
    public void Us4_sc1_a_hunt_three_bugs_a_red_and_a_green_give_the_expected_colony_with_each_aliens_events_in_order()
    {
        s.Report(Reports.Started());
        var report = s.Report(Reports.BugFound(new Bug("B1", "null name", "N.C.A"), new Bug("B2", "off by one"), new Bug("B3", "race")));
        var red = s.Report(Reports.AgentResults(new Result("N.C.A", "red")));
        var green = s.Report(Reports.AgentResults(new Result("N.C.A", "green")));
        var w = s.Worktree().WorktreePath.Replace("\\", "\\\\", StringComparison.Ordinal);

        JsonAssert.Equal(
            $$"""
            {"floyds":[{"worktree":"{{w}}","floyd":"at_site"}],"stale_worktrees":[],"tracked_tests":[],
             "aliens":[
              {"id":"{{report}}-0","worktree":"{{w}}","branch":"b1","source":"floyd_report","bug":"B1","description":"null name","test":"N.C.A","state":"dead","previous":null,"fix_commit":null,"stale":false,"priority":"unknown",
               "history":[{"state":"open","event_id":{{report}},"recorded_at":"{{Time(report)}}"},
                          {"state":"wounded","event_id":{{red}},"recorded_at":"{{Time(red)}}"},
                          {"state":"dead","event_id":{{green}},"recorded_at":"{{Time(green)}}"}]},
              {"id":"{{report}}-1","worktree":"{{w}}","branch":"b1","source":"floyd_report","bug":"B2","description":"off by one","test":null,"state":"open","previous":null,"fix_commit":null,"stale":false,"priority":"unknown",
               "history":[{"state":"open","event_id":{{report}},"recorded_at":"{{Time(report)}}"}]},
              {"id":"{{report}}-2","worktree":"{{w}}","branch":"b1","source":"floyd_report","bug":"B3","description":"race","test":null,"state":"open","previous":null,"fix_commit":null,"stale":false,"priority":"unknown",
               "history":[{"state":"open","event_id":{{report}},"recorded_at":"{{Time(report)}}"}]}]}
            """,
            Colony().ToJson());
    }

    [Fact]
    public void Us4_sc2_a_malformed_bug_report_is_rejected_by_the_store_and_no_alien_appears()
    {
        var report = Reports.BugFound(new Bug("B1"));
        report["detail"]!["count"] = 2;

        var result = s.TryReport(report);

        Assert.IsType<ReportRejected>(result);
        Assert.Empty(Colony().Aliens);
    }

    [Fact]
    public void A_store_with_no_database_gives_the_empty_colony()
    {
        JsonAssert.Equal("""{"floyds":[],"stale_worktrees":[],"tracked_tests":[],"aliens":[]}""", Colony().ToJson());
    }

    [Fact]
    public void The_same_events_read_twice_give_equal_colonies()
    {
        s.Report(Reports.BugFound(new Bug("B1", Test: "N.C.A")));
        s.Report(Reports.GameResults(1, new Result("N.C.B", "red")));
        s.Report(Reports.GameUnreadable(2));

        Assert.Equal(Colony().ToJson().ToJsonString(), Colony().ToJson().ToJsonString());
        Assert.NotEqual("{}", Colony().ToJson().ToJsonString());
    }

    [Fact]
    public void Two_worktrees_keep_separate_aliens_and_the_stale_mark_names_its_worktree()
    {
        s.Report(Reports.GameResults(1, new Result("N.C.A", "red")), "W1");
        s.Report(Reports.GameResults(1, new Result("N.C.A", "red")), "W2");
        s.Report(Reports.GameUnreadable(2), "W2");

        var json = Colony().ToJson();

        Assert.Equal(["b1", "b2"], json["aliens"]!.AsArray().Select(a => a!["branch"]!.GetValue<string>()));
        JsonAssert.Equal(
            $$"""[{"worktree":"{{s.Worktree("W2").WorktreePath.Replace("\\", "\\\\", StringComparison.Ordinal)}}","branch":"b2"}]""",
            json["stale_worktrees"]);
        JsonAssert.Equal("""["N.C.A"]""", json["tracked_tests"]);
    }
}
