using MarsTown.Store.Tests.Harness;

namespace MarsTown.Store.Tests;

/// <summary><c>marstown report</c> (FR-009, FR-012, contracts/marstown-cli.md).</summary>
public sealed class CliReportTests
{
    [Fact]
    public void Report_with_json_argument_stores_the_event_from_the_current_worktree_and_exits_0()
    {
        using var s = new ScenarioScript("W1");

        var outcome = Command.Run(s, "W1", "report", "--json", Reports.Make(feature: "002-colony-store"));

        Assert.Equal(0, outcome.Exit);
        JsonAssert.Equal("""{"status":"stored","event_id":1,"recorded_at":"2026-12-16T10:00:00.000Z"}""", outcome.Json);
        var row = s.History()["rows"]![0]!;
        Assert.Equal((s.Repo.PathOf("W1"), "b1"), ((string)row["worktree_path"]!, (string)row["branch"]!));
    }

    [Fact]
    public void Report_reads_standard_input_when_no_json_argument_is_given()
    {
        using var s = new ScenarioScript("W1");

        var outcome = Command.Run(s.Repo.PathOf("W1"), s.Clock, Reports.Make(agent: "Floyd"), "report");

        Assert.Equal(0, outcome.Exit);
        Assert.Equal("Floyd", (string?)s.History()["rows"]![0]!["agent"]);
    }

    [Fact]
    public void Report_on_standard_input_with_a_byte_order_mark_as_Windows_PowerShell_pipes_it_is_stored()
    {
        using var s = new ScenarioScript("W1");

        var outcome = Command.Run(s.Repo.PathOf("W1"), s.Clock, "﻿" + Reports.Make(agent: "Floyd") + "\r\n", "report");

        Assert.Equal(0, outcome.Exit);
        Assert.Equal("Floyd", (string?)s.History()["rows"]![0]!["agent"]);
    }

    [Fact]
    public void A_rejected_report_exits_1_with_the_reasons()
    {
        using var s = new ScenarioScript("W1");

        var outcome = Command.Run(s, "W1", "report", "--json", "{}");

        Assert.Equal(1, outcome.Exit);
        Assert.Equal("rejected", (string?)outcome.Json["status"]);
        Assert.Equal(4, outcome.Json["reasons"]!.AsArray().Count);
    }

    [Fact]
    public void Outside_a_repository_report_exits_2_and_creates_nothing()
    {
        using var s = new ScenarioScript();

        var outcome = Command.Run(s.Repo.OutsidePath, s.Clock, null, "report", "--json", Reports.Make());

        Assert.Equal(2, outcome.Exit);
        JsonAssert.Equal("""{"status":"error","message":"no git repository found"}""", outcome.Json);
        Assert.Empty(Directory.EnumerateFileSystemEntries(s.Repo.OutsidePath));
    }

    [Theory]
    [InlineData("report", "--jsn", "{}")]
    [InlineData("report", "--json")]
    [InlineData("launch")]
    [InlineData]
    public void Bad_arguments_exit_2_with_an_error(params string[] args)
    {
        using var s = new ScenarioScript("W1");

        var outcome = Command.Run(s, "W1", args);

        Assert.Equal(2, outcome.Exit);
        Assert.Equal("error", (string?)outcome.Json["status"]);
        Assert.False(File.Exists(s.Repo.DatabasePath));
    }
}
