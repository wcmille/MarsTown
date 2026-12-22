using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests.Scenarios;

/// <summary>
/// Edge Cases: a row written under a newer template version is listed under <c>skipped</c> with its id and version
/// and never read, by the in-worktree, spec-status and desk queries as by the history.
/// </summary>
public sealed class NewerVersionRowTests
{
    private const string Skipped = """[{"event_id":2,"template_version":3}]""";

    private static ScenarioScript WithNewerRow(string olderReport, string newerReport)
    {
        var s = new ScenarioScript("W1");
        s.Report("W1", olderReport);
        using var db = s.OpenDatabase();
        DirectSql.Execute(db, "INSERT INTO template_versions (version) VALUES (3);");
        DirectSql.Insert(db, s.Repo.PathOf("W1"), "b1", newerReport);
        return s;
    }

    [Fact]
    public void In_worktree_skips_the_newer_row_and_reads_the_rest()
    {
        // The direct insert is stamped with the database's own time, later than the test clock, so it is in the window.
        using var s = WithNewerRow(Reports.Make(agent: "Hodor"), Reports.Make(agent: "Ada", version: 3));

        var result = s.Query("main", q => q.InWorktree(null));

        JsonAssert.Equal(Skipped, result["skipped"]);
        Assert.Equal(new[] { "Hodor" }, result["rows"]!.AsArray().Select(r => (string)r!["agent"]!));
    }

    [Fact]
    public void Spec_status_skips_the_newer_row_and_reads_the_rest()
    {
        using var s = WithNewerRow(
            Reports.Make(agent: "Scrooge", kind: "spec_status", feature: "001-a", detailJson: """{"status":"Draft"}"""),
            Reports.Make(agent: "Scrooge", kind: "spec_status", feature: "002-b", version: 3, detailJson: """{"status":"Planned"}"""));

        var result = s.Query("main", q => q.SpecStatus(null));

        JsonAssert.Equal(Skipped, result["skipped"]);
        Assert.Equal(new[] { "001-a" }, result["rows"]!.AsArray().Select(r => (string)r!["feature"]!));
    }

    [Fact]
    public void Open_questions_skip_the_newer_row_and_read_the_rest()
    {
        using var s = WithNewerRow(Reports.Make(agent: "Hodor", kind: "question"), Reports.Make(agent: "Ada", kind: "question", version: 3));

        var result = s.Query("main", q => q.OpenQuestions());

        JsonAssert.Equal(Skipped, result["skipped"]);
        Assert.Equal(new[] { "Hodor" }, result["rows"]!.AsArray().Select(r => (string)r!["agent"]!));
    }
}
