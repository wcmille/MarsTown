using MarsTown.Aliens.Tests.Harness;
using MarsTown.Store;

namespace MarsTown.Aliens.Tests.Scenarios;

/// <summary>T003: the reader gives the events the projection needs, oldest first, through the real store (contracts/aliens-library.md).</summary>
public sealed class StoreEventReaderTests : IDisposable
{
    private readonly AlienStore s = new();

    public void Dispose() => s.Dispose();

    [Fact]
    public void Floyds_hunt_his_bugs_the_test_results_and_the_closes_are_read_oldest_first_with_their_detail()
    {
        var started = s.Report(Reports.Started());
        var bugs = s.Report(Reports.BugFound(new Bug("B1"), new Bug("B2"), new Bug("B3", Test: "N.C.M")));
        var agentRun = s.Report(Reports.AgentResults(new Result("N.C.M", "red")));
        var gameRun = s.Report(Reports.GameResults(1, new Result("N.C.M", "green")));
        var closed = s.Report(Reports.AlienClosed($"{bugs}-0"));
        var done = s.Report(Reports.Done());

        var rows = StoreEventReader.Read(s.Store());

        Assert.Equal([started, bugs, agentRun, gameRun, closed, done], rows.Select(r => r.Id));
        Assert.Equal(["started", "bug_found", "test_result", "test_result", "alien_closed", "done"], rows.Select(r => r.Kind));
        var bugRow = rows[1];
        Assert.Equal(3, bugRow.Detail!["count"]!.GetValue<int>());
        Assert.Equal("N.C.M", bugRow.Detail["bugs"]![2]!["test"]!.GetValue<string>());
        Assert.Equal(2, bugRow.TemplateVersion);
        Assert.Equal("Floyd", bugRow.Agent);
        Assert.Equal(s.Worktree().WorktreePath, bugRow.WorktreePath);
        Assert.Equal("b1", bugRow.Branch);
        Assert.Equal("game", rows[3].Detail!["source"]!.GetValue<string>());
        Assert.Equal("MarsTown", rows[3].Agent);
        Assert.Equal("commander", rows[4].Actor);
        Assert.Equal(ColonyStore.FormatTime(TestClockStart.Plus(2)), bugRow.RecordedAt);
    }

    [Fact]
    public void Another_agents_started_and_done_and_progress_are_not_read()
    {
        s.Report(Reports.Started("Hodor"));
        s.Report(Reports.Done("Hodor"));
        var floyd = s.Report(Reports.Started());

        var rows = StoreEventReader.Read(s.Store());

        Assert.Equal([floyd], rows.Select(r => r.Id));
    }

    [Fact]
    public void A_version_1_bug_found_is_read_for_the_projector_to_ignore()
    {
        var v1 = s.Report(Reports.BugFoundV1());

        var row = Assert.Single(StoreEventReader.Read(s.Store()));

        Assert.Equal(v1, row.Id);
        Assert.Equal(1, row.TemplateVersion);
        Assert.Null(row.Detail);
    }

    [Fact]
    public void A_row_of_a_newer_template_version_is_skipped()
    {
        var known = s.Report(Reports.Started());
        s.InsertNewerVersionRow("done");

        var rows = StoreEventReader.Read(s.Store());

        Assert.Equal([known], rows.Select(r => r.Id));
    }

    [Fact]
    public void Events_of_every_worktree_are_read()
    {
        var one = s.Report(Reports.BugFound(new Bug("B1")), "W1");
        var two = s.Report(Reports.BugFound(new Bug("B1")), "W2");

        var rows = StoreEventReader.Read(s.Store("W1"));

        Assert.Equal([one, two], rows.Select(r => r.Id));
        Assert.Equal(["b1", "b2"], rows.Select(r => r.Branch));
    }

    [Fact]
    public void A_store_with_no_database_gives_no_rows()
    {
        Assert.Empty(StoreEventReader.Read(s.Store()));
    }

    [Fact]
    public void A_store_that_cannot_be_read_gives_no_rows_and_no_exception()
    {
        var path = s.Worktree().DatabasePath;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "this is not a SQLite database, it is plain text that is long enough to be read as a header....");

        Assert.Empty(StoreEventReader.Read(s.Store()));
    }

    /// <summary>The harness clock moves one second before each report.</summary>
    private static class TestClockStart
    {
        public static DateTimeOffset Plus(int seconds) => MarsTown.Store.Tests.Harness.TestClock.DefaultStart.AddSeconds(seconds);
    }
}
