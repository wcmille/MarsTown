using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Constraints;

/// <summary>Edge Cases: the database file is missing, locked or not a database; reads never change it.</summary>
public sealed class StoreFileTests
{
    [Fact]
    public void A_report_while_another_writer_holds_the_lock_fails_with_a_clear_error_and_reads_still_work()
    {
        using var s = new ScenarioScript("W1");
        s.Report("W1", Reports.Make(agent: "Hodor", feature: "002-colony-store"));
        var store = new ColonyStore(s.RepositoryAt("W1"), s.Clock) { BusyTimeout = TimeSpan.FromMilliseconds(200) };
        using var holder = s.OpenDatabase();
        DirectSql.Execute(holder, "BEGIN EXCLUSIVE;");

        var error = Assert.Throws<StoreException>(() => store.Report(Reports.Make(agent: "Floyd")));
        var history = store.History(new HistoryFilter());
        var onFeature = store.OnFeature("002-colony-store");
        DirectSql.Execute(holder, "ROLLBACK;");

        Assert.Equal("the colony database is locked by another writer; try again", error.Message);
        Assert.Single(history.Rows);
        Assert.Equal("on it", onFeature.Answer);
        Assert.Equal(1, s.EventCount());
    }

    [Fact]
    public void A_file_that_is_not_a_database_gives_a_clear_error_and_queries_leave_it_unchanged()
    {
        using var s = new ScenarioScript("W1");
        Directory.CreateDirectory(Path.GetDirectoryName(s.Repo.DatabasePath)!);
        var garbage = Enumerable.Range(0, 4096).Select(i => (byte)(i * 7)).ToArray();
        File.WriteAllBytes(s.Repo.DatabasePath, garbage);
        var store = s.Store("W1");

        var read = Assert.Throws<StoreException>(() => store.AgentsNow());
        var write = Assert.Throws<StoreException>(() => store.Report(Reports.Make()));

        var expected = $"the colony database is not a valid SQLite database: {s.Repo.DatabasePath}";
        Assert.Equal((expected, expected), (read.Message, write.Message));
        Assert.Equal(garbage, File.ReadAllBytes(s.Repo.DatabasePath));
    }

    [Fact]
    public void The_command_reports_a_bad_database_as_a_tool_error()
    {
        using var s = new ScenarioScript("W1");
        Directory.CreateDirectory(Path.GetDirectoryName(s.Repo.DatabasePath)!);
        File.WriteAllText(s.Repo.DatabasePath, "this is not SQLite, it is a text file long enough to have a header....................");

        var outcome = Command.Run(s, "W1", "query", "--view", "agents-now");

        Assert.Equal(2, outcome.Exit);
        Assert.Equal("error", (string?)outcome.Json["status"]);
    }

    [Fact]
    public void Queries_leave_the_database_intact()
    {
        using var s = new ScenarioScript("W1");
        s.Report("W1", Reports.Make(agent: "Hodor", feature: "002-colony-store"));
        var store = s.Store("main");

        for (var i = 0; i < 3; i++)
        {
            store.AgentsNow();
            store.History(new HistoryFilter { Agent = "Hodor" });
            store.OnFeature("002-colony-store");
            store.InWorktree(s.Repo.PathOf("W1"));
            store.SpecStatus("Planned");
        }

        using var db = s.OpenDatabase();
        Assert.Equal("ok", DirectSql.Scalar(db, "PRAGMA integrity_check;"));
        Assert.Equal(1L, DirectSql.Scalar(db, "SELECT count(*) FROM events;"));
    }

    [Fact]
    public void If_the_database_rules_reject_a_report_the_validator_passed_it_is_rejected_not_a_crash()
    {
        using var s = new ScenarioScript("W1");
        s.Report("W1", Reports.Make());
        using (var db = s.OpenDatabase())
        {
            DirectSql.Execute(db, "PRAGMA foreign_keys = OFF; DELETE FROM template_versions; INSERT INTO template_versions VALUES (9);");
        }

        var result = s.Report("W1", Reports.Make(agent: "Floyd"));

        s.Expect(
            """{"status":"rejected","reasons":[{"field":"template_version","message":"unknown template version 1; accepted versions: 9"}]}""",
            result);
        Assert.Equal(1, s.EventCount());
    }

    [Fact]
    public void A_report_where_the_store_folder_cannot_be_created_gives_a_clear_error()
    {
        using var s = new ScenarioScript("W1");
        File.WriteAllText(Path.Combine(s.Repo.CommonDir, "marstown"), "a file where the folder should be");

        var error = Assert.Throws<StoreException>(() => s.Store("W1").Report(Reports.Make()));

        Assert.StartsWith("the colony database cannot be created: ", error.Message, StringComparison.Ordinal);
    }
}
