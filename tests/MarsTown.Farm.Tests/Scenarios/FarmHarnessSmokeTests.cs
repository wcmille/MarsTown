using MarsTown.Farm.Report;
using MarsTown.Farm.Tests.Harness;

namespace MarsTown.Farm.Tests.Scenarios;

public sealed class FarmHarnessSmokeTests
{
    [Fact]
    public void A_fake_report_folder_is_read_with_its_run_date()
    {
        using var folder = new FakeReportFolder { RunDate = new DateTime(2026, 12, 14, 8, 30, 0) };
        folder.File("src/A.cs", cx: 40, line: 90);

        var report = new ReportReader().Read(folder.Write());

        Assert.NotNull(report);
        Assert.Equal(new DateTime(2026, 12, 14, 8, 30, 0), report.RunDate);
    }
}
