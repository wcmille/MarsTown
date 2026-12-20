using MarsTown.Farm.Report;
using MarsTown.Farm.Tests.Harness;

namespace MarsTown.Farm.Tests.Scenarios;

public sealed class Us1ReportReaderTests
{
    [Fact]
    public void The_summary_gives_run_date_commit_and_no_stale_flag()
    {
        using var folder = new FakeReportFolder { Commit = "def5678", CommitsSinceCoverage = 29 };

        var report = new ReportReader().Read(folder.Write());

        Assert.NotNull(report);
        Assert.Equal("2026-12-16 09:10", report.RunDateText);
        Assert.Equal("def5678", report.Commit);
        Assert.False(report.FlaggedStale);
    }

    [Fact]
    public void Coverage_thirty_commits_old_is_flagged_stale()
    {
        using var folder = new FakeReportFolder { CommitsSinceCoverage = 30 };

        var report = new ReportReader().Read(folder.Write());

        Assert.NotNull(report);
        Assert.True(report.FlaggedStale);
    }

    [Fact]
    public void Hotspot_rows_are_read_with_n_a_as_no_figure()
    {
        using var folder = new FakeReportFolder();
        folder.File("src/A.cs", cx: 40, line: 90, branch: 85, fast: 70, loc: 400)
              .File("src/B.cs", cx: 10, line: null, branch: null, fast: null, loc: 50);

        var report = new ReportReader().Read(folder.Write());

        Assert.NotNull(report);
        Assert.Equal(
            [new ReportFile("src/A.cs", 400, 40, 90, 85, 70), new ReportFile("src/B.cs", 50, 10, null, null, null)],
            report.Files);
    }

    [Fact]
    public void The_not_measured_table_is_read_with_its_reasons()
    {
        using var folder = new FakeReportFolder();
        folder.File("src/A.cs", cx: 40, line: 90)
              .NotMeasured("src/Shader.cs", cx: 7, loc: 30, why: "GPU shader | no data");

        var report = new ReportReader().Read(folder.Write());

        Assert.NotNull(report);
        Assert.Equal([new NotMeasuredFile("src/Shader.cs", 7, 30, "GPU shader | no data")], report.NotMeasured);
    }

    [Fact]
    public void A_dash_in_the_fast_column_is_no_figure()
    {
        using var folder = new FakeReportFolder();
        folder.File("src/A.cs", cx: 4, line: 90);
        var path = folder.Write();
        var hotspots = Path.Combine(path, "hotspots.md");
        File.WriteAllText(hotspots, File.ReadAllText(hotspots).Replace("| 90 | 60 |", "| 90 | - |", StringComparison.Ordinal));

        var report = new ReportReader().Read(path);

        Assert.NotNull(report);
        Assert.Null(Assert.Single(report.Files).FastCoverage);
    }

    [Fact]
    public void A_missing_folder_gives_null_and_no_exception()
    {
        var missing = Path.Combine(Path.GetTempPath(), "marstown-tests", "no-such-" + Guid.NewGuid().ToString("N"));

        Assert.Null(new ReportReader().Read(missing));
    }

    [Fact]
    public void A_summary_without_hotspots_gives_a_report_with_no_files()
    {
        using var folder = new FakeReportFolder();
        File.Delete(Path.Combine(folder.Write(), "hotspots.md"));

        var report = new ReportReader().Read(folder.Folder);

        Assert.NotNull(report);
        Assert.Empty(report.Files);
        Assert.Empty(report.NotMeasured);
    }

    [Fact]
    public void Only_the_Markdown_is_read_never_the_html()
    {
        using var folder = new FakeReportFolder();
        Directory.CreateDirectory(folder.Folder);
        File.WriteAllText(Path.Combine(folder.Folder, "index.html"), "<p>Run 2026-12-16 09:10, commit `abc1234`</p>");

        Assert.Null(new ReportReader().Read(folder.Folder));
    }

    [Fact]
    public void An_escaped_trailing_pipe_without_a_closing_pipe_is_kept_as_a_pipe()
    {
        using var folder = new FakeReportFolder();
        folder.File("src/A.cs", cx: 4, line: 90);
        var path = folder.Write();
        var hotspots = Path.Combine(path, "hotspots.md");
        File.WriteAllText(
            hotspots,
            "## Not measured\n| file | cx | LOC | why |\n| --- | --- | --- | --- |\n| `a.cs` | 10 | 5 | foo \\|\n");

        var report = new ReportReader().Read(path);

        Assert.NotNull(report);
        Assert.Equal("foo |", Assert.Single(report.NotMeasured).Reason);
    }
}
