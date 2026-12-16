using MarsTown.Farm.Report;

namespace MarsTown.Farm.Tests.Floyd;

public sealed class BadRunDateTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "floyd-report-" + Guid.NewGuid().ToString("N"));

    public BadRunDateTests() => Directory.CreateDirectory(folder);

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Fact]
    public void A_run_line_with_an_impossible_date_reads_as_no_report_not_an_error()
    {
        File.WriteAllText(Path.Combine(folder, "summary.md"), "Run 2026-13-45 99:99, commit `abc1234`\n");

        Assert.Null(new ReportReader().Read(folder));
    }
}
