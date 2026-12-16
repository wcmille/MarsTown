using MarsTown.Store.Tests.Harness;
using Microsoft.Data.Sqlite;

namespace MarsTown.Store.Tests.Constraints;

/// <summary>US2 scenario 5 and FR-013: an agent without the command inserts rows directly; the database enforces the template.</summary>
public sealed class DirectInsertTests
{
    [Theory]
    [MemberData(nameof(MalformedReports.Cases), MemberType = typeof(MalformedReports))]
    public void US2_5_a_malformed_direct_insert_is_rejected_by_the_database_naming_the_problem(
        string name, string report, string field, string message)
    {
        using var s = new ScenarioScript("W1");
        s.Report("W1", Reports.Make());
        using var db = s.OpenDatabase();

        var error = Assert.Throws<SqliteException>(() => Insert(db, s.Repo.PathOf("W1"), "b1", report));

        Assert.True(error.Message.Contains($"{field}: {message}", StringComparison.Ordinal), $"{name}: got {error.Message}");
        Assert.Equal(1, s.EventCount());
    }

    [Fact]
    public void US2_5_a_valid_direct_insert_is_stored_and_a_later_query_returns_it()
    {
        using var s = new ScenarioScript("W1");
        s.Report("W1", Reports.Make());
        using (var db = s.OpenDatabase())
        {
            Insert(db, s.Repo.PathOf("W1"), "b1", Reports.Make(agent: "Belle", kind: "progress", feature: "011-research", placeType: "lab", message: "by hand"));
        }

        var row = s.History()["rows"]![1]!;

        s.Expect(
            """
            {"event_id":2,"recorded_at":null,"worktree_path":"{W1}","branch":"b1","template_version":1,"actor":"agent",
             "agent":"Belle","kind":"progress","feature":"011-research","place_type":"lab","message":"by hand","detail":null}
            """,
            WithoutTime(row));
        Assert.Matches(@"^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d\.\d{3}Z$", (string?)row["recorded_at"]);
    }

    [Theory]
    [InlineData("agent", "Floyd")]
    [InlineData("kind", "done")]
    [InlineData("actor", "watney")]
    [InlineData("template_version", "2")]
    [InlineData("feature", "003-other")]
    [InlineData("place_type", "farm")]
    [InlineData("message", "different")]
    [InlineData("detail", "{\"a\":1}")]
    public void A_direct_insert_whose_column_disagrees_with_its_report_is_rejected(string column, string value)
    {
        using var s = new ScenarioScript("W1");
        s.Report("W1", Reports.Make());
        using var db = s.OpenDatabase();
        if (column == "template_version")
        {
            Execute(db, "INSERT INTO template_versions (version) VALUES (2);");
        }

        var error = Assert.Throws<SqliteException>(() =>
            Insert(db, s.Repo.PathOf("W1"), "b1", Reports.Make(feature: "002-colony-store", message: "m"), (column, value)));

        Assert.Contains($"{column}: column '{column}' does not match the report", error.Message, StringComparison.Ordinal);
        Assert.Equal(1, s.EventCount());
    }

    [Theory]
    [InlineData("worktree_path", "")]
    [InlineData("worktree_path", "  ")]
    [InlineData("branch", "")]
    public void A_direct_insert_without_its_worktree_key_is_rejected(string column, string value)
    {
        using var s = new ScenarioScript("W1");
        s.Report("W1", Reports.Make());
        using var db = s.OpenDatabase();
        var path = column == "worktree_path" ? value : s.Repo.PathOf("W1");
        var branch = column == "branch" ? value : "b1";

        var error = Assert.Throws<SqliteException>(() => Insert(db, path, branch, Reports.Make()));

        Assert.Contains($"{column}: '{column}' must not be blank", error.Message, StringComparison.Ordinal);
        Assert.Equal(1, s.EventCount());
    }

    [Theory]
    [InlineData("actor", """{"template_version":1,"actor":"robot","agent":"Hodor","kind":"started"}""")]
    [InlineData("kind", """{"template_version":1,"actor":"agent","agent":"Hodor","kind":"dance"}""")]
    [InlineData("agent", """{"template_version":1,"actor":"agent","agent":"","kind":"started"}""")]
    [InlineData("report", "not JSON")]
    public void Table_checks_still_hold_when_a_client_drops_the_insert_trigger(string check, string report)
    {
        using var s = new ScenarioScript("W1");
        s.Report("W1", Reports.Make());
        using var db = s.OpenDatabase();
        Execute(db, "DROP TRIGGER events_check_insert;");

        var error = Assert.Throws<SqliteException>(() => Insert(db, s.Repo.PathOf("W1"), "b1", report));

        Assert.Contains($"CHECK constraint failed: {check}", error.Message, StringComparison.Ordinal);
    }

    private static void Insert(SqliteConnection db, string worktreePath, string branch, string report, (string Column, string Value)? overrideColumn = null) =>
        DirectSql.Insert(db, worktreePath, branch, report, overrideColumn);

    private static void Execute(SqliteConnection db, string sql) => DirectSql.Execute(db, sql);

    private static System.Text.Json.Nodes.JsonNode WithoutTime(System.Text.Json.Nodes.JsonNode row)
    {
        var copy = row.DeepClone();
        copy["recorded_at"] = null;
        return copy;
    }
}
