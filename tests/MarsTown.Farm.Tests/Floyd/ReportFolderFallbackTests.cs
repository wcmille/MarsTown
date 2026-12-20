using MarsTown.Farm.Days;
using MarsTown.Farm.Plots;
using MarsTown.Farm.Report;
using MarsTown.Farm.Tests.Harness;
using MarsTown.Store.Tests.Harness;

namespace MarsTown.Farm.Tests.Floyd;

public sealed class ReportFolderFallbackTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "floyd-report-folder-" + Guid.NewGuid().ToString("N"));
    private readonly PlotRect area = new(0, 0, 100, 100);

    public ReportFolderFallbackTests() => Directory.CreateDirectory(root);

    public void Dispose()
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Falls_back_to_metrics_when_dev_tools_is_missing()
    {
        var metrics = Path.Combine(root, "metrics");
        new FakeReportFolder(metrics).File("src/FromMetrics.cs", cx: 10, line: 90).Write();

        Assert.Equal(metrics, NewDay.ReportFolder(root));

        var farm = FarmNow.Read(root, new ReportReader(), events: null, new TestClock(), area, _ => true);
        Assert.Equal(FarmState.Fresh, farm.State);
        Assert.Single(farm.Plots);
    }

    [Fact]
    public void Falls_back_to_metrics_when_dev_tools_has_no_summary()
    {
        Directory.CreateDirectory(Path.Combine(root, FarmSettings.ReportFolder));
        var metrics = Path.Combine(root, "metrics");
        new FakeReportFolder(metrics).File("src/FromMetrics.cs", cx: 10, line: 90).Write();

        Assert.Equal(metrics, NewDay.ReportFolder(root));

        var farm = FarmNow.Read(root, new ReportReader(), events: null, new TestClock(), area, _ => true);
        Assert.Equal(FarmState.Fresh, farm.State);
        Assert.Single(farm.Plots);
    }

    [Fact]
    public void Prefers_dev_tools_when_both_folders_have_summary()
    {
        var devTools = Path.Combine(root, FarmSettings.ReportFolder);
        var metrics = Path.Combine(root, "metrics");
        new FakeReportFolder(devTools).File("src/FromDevTools.cs", cx: 10, line: 90).Write();
        new FakeReportFolder(metrics).File("src/FromMetrics.cs", cx: 10, line: 20).Write();

        Assert.Equal(devTools, NewDay.ReportFolder(root));

        var farm = FarmNow.Read(root, new ReportReader(), events: null, new TestClock(), area, _ => true);
        Assert.Equal(FarmState.Fresh, farm.State);
        Assert.Equal("src/FromDevTools.cs", Assert.Single(farm.Plots).Path);
    }

    [Fact]
    public void Handles_missing_reports_in_both_folders_cleanly()
    {
        var folder = NewDay.ReportFolder(root);
        Assert.Null(new ReportReader().Read(folder));

        var farm = FarmNow.Read(root, new ReportReader(), events: null, new TestClock(), area, _ => true);
        Assert.Equal(FarmState.Empty, farm.State);
        Assert.Empty(farm.Plots);
    }
}
