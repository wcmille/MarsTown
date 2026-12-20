using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests;

/// <summary><c>marstown query</c> (FR-010, FR-011, FR-012, contracts/marstown-cli.md).</summary>
public sealed class CliQueryTests
{
    [Fact]
    public void Query_on_feature_from_another_worktree_names_the_agent()
    {
        using var s = new ScenarioScript("W1", "W2");
        Command.Run(s, "W1", "report", "--json", Reports.Make(agent: "Hodor", feature: "002-colony-store"));

        var outcome = Command.Run(s, "W2", "query", "--on-feature", "002-colony-store");

        Assert.Equal(0, outcome.Exit);
        s.Expect(
            """
            {"status":"ok","query":"on-feature","answer":"on it","skipped":[],
             "rows":[{"event_id":1,"agent":"Hodor","worktree_path":"{W1}","branch":"b1","feature":"002-colony-store","last_report_at":"2026-12-16T10:00:00.000Z"}]}
            """,
            outcome.Json);
    }

    [Fact]
    public void Query_in_worktree_answers_nobody_when_the_agent_finished()
    {
        using var s = new ScenarioScript("W1", "W2");
        Command.Run(s, "W1", "report", "--json", Reports.Make(agent: "Hodor"));
        Command.Run(s, "W1", "report", "--json", Reports.Make(agent: "Hodor", kind: "done"));

        var outcome = Command.Run(s, "W2", "query", "--in-worktree", s.Repo.PathOf("W1"));

        Assert.Equal(0, outcome.Exit);
        JsonAssert.Equal("""{"status":"ok","query":"in-worktree","answer":"nobody","rows":[],"skipped":[]}""", outcome.Json);
    }

    [Fact]
    public void Query_before_any_report_answers_nobody_and_creates_no_database()
    {
        using var s = new ScenarioScript("W1");

        var outcome = Command.Run(s, "W1", "query", "--on-feature", "002-colony-store");

        Assert.Equal(0, outcome.Exit);
        Assert.Equal("nobody", (string?)outcome.Json["answer"]);
        Assert.False(Directory.Exists(Path.GetDirectoryName(s.Repo.DatabasePath)));
    }

    [Fact]
    public void Query_outside_a_repository_exits_2()
    {
        using var s = new ScenarioScript();

        var outcome = Command.Run(s.Repo.OutsidePath, s.Clock, null, "query", "--on-feature", "002-colony-store");

        Assert.Equal(2, outcome.Exit);
        JsonAssert.Equal("""{"status":"error","message":"no git repository found"}""", outcome.Json);
    }

    [Theory]
    [InlineData("query needs one of --on-feature, --in-worktree, --view or --history", "query")]
    [InlineData("option '--on-feature' needs a value", "query", "--on-feature")]
    [InlineData("query takes only one of --on-feature, --in-worktree, --view or --history", "query", "--on-feature", "a", "--in-worktree", "b")]
    [InlineData("'--agent' applies only to --history", "query", "--on-feature", "a", "--agent", "Hodor")]
    [InlineData("unknown argument '--expiry'", "query", "--expiry", "5")]
    public void Bad_query_arguments_exit_2_with_an_error_naming_the_problem(string message, params string[] args)
    {
        using var s = new ScenarioScript("W1");

        var outcome = Command.Run(s, "W1", args);

        Assert.Equal(2, outcome.Exit);
        JsonAssert.Equal($$"""{"status":"error","message":"{{message}}"}""", outcome.Json);
    }
}
