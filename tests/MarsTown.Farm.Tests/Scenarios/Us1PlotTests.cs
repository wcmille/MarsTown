using System.Globalization;
using MarsTown.Farm.Plots;
using MarsTown.Farm.Report;

namespace MarsTown.Farm.Tests.Scenarios;

public sealed class Us1PlotTests
{
    private static readonly PlotRect Area = new(0, 0, 800, 500);

    internal static CodeReport Report(IEnumerable<ReportFile> files, IEnumerable<NotMeasuredFile>? notMeasured = null) =>
        new(new DateTime(2026, 12, 16, 9, 10, 0), "abc1234", false, [.. files], [.. notMeasured ?? []]);

    internal static ReportFile File(string path, int? cx, double? line) => new(path, 100, cx, line, 70, 60);

    private static FarmView Derive(CodeReport report, Func<string, bool>? exists = null) =>
        FarmDeriver.Derive(report, FarmState.Fresh, Area, exists);

    private static Plot PlotOf(FarmView farm, string path) => Assert.Single(farm.Plots, p => p.Path == path);

    [Fact]
    public void Plot_areas_follow_complexity_four_to_one()
    {
        var farm = Derive(Report([File("src/A.cs", 40, 90), File("src/B.cs", 10, 90)]));

        var a = PlotOf(farm, "src/A.cs");
        var b = PlotOf(farm, "src/B.cs");
        Assert.Equal(40, a.Weight);
        Assert.Equal(10, b.Weight);
        Assert.Equal(4.0, a.Rect.Area / b.Rect.Area, 6);
        Assert.Equal(Area.Area, a.Rect.Area + b.Rect.Area, 6);
    }

    [Theory]
    [InlineData(90.0, PlotState.Healthy)]
    [InlineData(30.0, PlotState.Broken)]
    [InlineData(65.0, PlotState.Struggling)]
    [InlineData(80.0, PlotState.Healthy)]
    [InlineData(79.9, PlotState.Struggling)]
    [InlineData(50.0, PlotState.Struggling)]
    [InlineData(49.9, PlotState.Broken)]
    [InlineData(0.0, PlotState.Broken)]
    public void Line_coverage_gives_the_state(double line, PlotState expected)
    {
        var farm = Derive(Report([File("src/A.cs", 10, line)]));

        Assert.Equal(expected, PlotOf(farm, "src/A.cs").State);
    }

    [Fact]
    public void No_figure_and_a_not_measured_row_are_not_measured_never_broken()
    {
        var farm = Derive(Report([File("src/A.cs", 10, null)], [new NotMeasuredFile("src/S.cs", 8, 30, "GPU shader")]));

        Assert.Equal(PlotState.NotMeasured, PlotOf(farm, "src/A.cs").State);
        Assert.Equal(PlotState.NotMeasured, PlotOf(farm, "src/S.cs").State);
        Assert.Equal(8, PlotOf(farm, "src/S.cs").Weight);
    }

    [Fact]
    public void Zero_or_missing_complexity_gets_weight_one_and_a_label()
    {
        var farm = Derive(Report([File("src/A.cs", 10, 90), File("src/Zero.cs", 0, 90), File("src/None.cs", null, 90)]));

        Assert.Equal("A.cs", PlotOf(farm, "src/A.cs").Label);
        foreach (var path in new[] { "src/Zero.cs", "src/None.cs" })
        {
            Assert.Equal(1, PlotOf(farm, path).Weight);
            Assert.Equal("no complexity", PlotOf(farm, path).Label);
        }
    }

    [Fact]
    public void Plots_under_one_percent_are_grouped_with_the_worst_state()
    {
        var farm = Derive(Report([
            File("src/Big.cs", 1000, 90),
            File("src/s1.cs", 5, 90),
            File("src/s2.cs", 5, 30),
            File("src/s3.cs", 5, 65),
            File("src/s4.cs", 5, null),
        ]));

        var group = Assert.Single(farm.Plots, p => p.Members.Count > 0);
        Assert.Equal("group:4", group.Path);
        Assert.Equal("4 small files", group.Label);
        Assert.Equal(20, group.Weight);
        Assert.Equal(PlotState.Broken, group.State);
        Assert.Equal(["src/s1.cs", "src/s2.cs", "src/s3.cs", "src/s4.cs"], group.Members);
        Assert.Equal(2, farm.Plots.Count);
    }

    [Fact]
    public void A_group_of_not_measured_files_only_is_not_measured()
    {
        var farm = Derive(Report([File("src/Big.cs", 1000, 90), File("src/s1.cs", 5, null), File("src/s2.cs", 5, null)]));

        Assert.Equal(PlotState.NotMeasured, Assert.Single(farm.Plots, p => p.Members.Count > 0).State);
    }

    [Fact]
    public void A_file_gone_from_the_repo_gets_no_plot_and_is_listed()
    {
        var farm = Derive(Report([File("src/A.cs", 10, 90), File("src/Old.cs", 10, 90)]), exists: p => p != "src/Old.cs");

        Assert.Equal(["src/A.cs"], farm.Plots.Select(p => p.Path));
        Assert.Equal(["src/Old.cs"], farm.GoneFiles);
    }

    [Fact]
    public void A_very_large_report_still_fits_the_area()
    {
        var files = Enumerable.Range(0, 600).Select(i => File($"src/F{i:000}.cs", 1 + (i * 7 % 90), 60 + (i % 40)));

        var farm = Derive(Report(files));

        Assert.NotEmpty(farm.Plots);
        Assert.All(farm.Plots, p =>
        {
            Assert.True(p.Rect.X >= -1e-6 && p.Rect.Y >= -1e-6, p.Path);
            Assert.True(p.Rect.X + p.Rect.Width <= Area.Width + 1e-6, p.Path);
            Assert.True(p.Rect.Y + p.Rect.Height <= Area.Height + 1e-6, p.Path);
        });
        Assert.Equal(Area.Area, farm.Plots.Sum(p => p.Rect.Area), 3);
    }

    [Fact]
    public void Plots_are_ordered_by_weight_then_path()
    {
        var farm = Derive(Report([File("src/B.cs", 10, 90), File("src/C.cs", 30, 90), File("src/A.cs", 10, 90)]));

        Assert.Equal(["src/C.cs", "src/A.cs", "src/B.cs"], farm.Plots.Select(p => p.Path));
    }

    [Fact]
    public void The_same_report_gives_the_same_farm()
    {
        var files = Enumerable.Range(0, 50).Select(i => File($"src/F{i:00}.cs", 1 + (i * 13 % 40), i * 2)).ToList();

        var first = Derive(Report(files));

        Assert.True(first.Plots.Count > 10);
        Assert.Equal(Describe(first), Describe(Derive(Report(Enumerable.Reverse(files)))));
    }

    private static string Describe(FarmView farm) => string.Join(
        "\n",
        farm.Plots.Select(p => string.Create(
            CultureInfo.InvariantCulture,
            $"{p.Path} {p.Label} {p.Weight} {p.State} {p.Rect.X:R} {p.Rect.Y:R} {p.Rect.Width:R} {p.Rect.Height:R} {string.Join(',', p.Members)}")));
}
