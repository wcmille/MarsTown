using MarsTown.Farm.Plots;
using MarsTown.Farm.Report;

namespace MarsTown.Farm.Tests.Scenarios;

public sealed class Us1FarmStateTests
{
    private static readonly PlotRect Area = new(0, 0, 800, 500);
    private static readonly DateOnly Today = new(2026, 12, 16);

    private static CodeReport ReportRunOn(DateTime runDate, bool flagged = false) =>
        Us1PlotTests.Report([Us1PlotTests.File("src/A.cs", 10, 90)]) with { RunDate = runDate, FlaggedStale = flagged };

    [Fact]
    public void No_report_is_an_empty_farm_labeled_no_data_without_error()
    {
        var state = FarmDeriver.FarmStateOf(null, Today);
        var farm = FarmDeriver.Derive(null, state, Area);

        Assert.Equal(FarmState.Empty, farm.State);
        Assert.Equal("no data", farm.Label);
        Assert.Empty(farm.Plots);
    }

    [Fact]
    public void A_report_run_today_is_fresh()
    {
        Assert.Equal(FarmState.Fresh, FarmDeriver.FarmStateOf(ReportRunOn(new DateTime(2026, 12, 16, 9, 0, 0)), Today));
    }

    [Fact]
    public void A_report_seven_days_old_is_still_fresh()
    {
        Assert.Equal(FarmState.Fresh, FarmDeriver.FarmStateOf(ReportRunOn(new DateTime(2026, 12, 9, 9, 0, 0)), Today));
    }

    [Fact]
    public void A_report_older_than_seven_days_is_stale_and_keeps_its_plots()
    {
        var report = ReportRunOn(new DateTime(2026, 12, 8, 23, 59, 0));
        var state = FarmDeriver.FarmStateOf(report, Today);
        var farm = FarmDeriver.Derive(report, state, Area);

        Assert.Equal(FarmState.Stale, farm.State);
        Assert.Equal("stale", farm.Label);
        Assert.Single(farm.Plots);
    }

    [Fact]
    public void A_report_with_the_STALE_flag_is_stale()
    {
        Assert.Equal(FarmState.Stale, FarmDeriver.FarmStateOf(ReportRunOn(new DateTime(2026, 12, 16, 9, 0, 0), flagged: true), Today));
    }

    [Fact]
    public void A_failed_last_day_makes_a_fresh_report_stale_but_no_report_stays_empty()
    {
        Assert.Equal(FarmState.Stale, FarmDeriver.FarmStateOf(ReportRunOn(new DateTime(2026, 12, 16, 9, 0, 0)), Today, lastDayFailed: true));
        Assert.Equal(FarmState.Empty, FarmDeriver.FarmStateOf(null, Today, lastDayFailed: true));
    }

    [Fact]
    public void A_fresh_farm_has_no_label()
    {
        var report = ReportRunOn(new DateTime(2026, 12, 16, 9, 0, 0));

        Assert.Null(FarmDeriver.Derive(report, FarmState.Fresh, Area).Label);
    }
}
