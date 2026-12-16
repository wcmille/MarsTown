using MarsTown.Farm.Runners;

namespace MarsTown.Farm.Tests.Scenarios;

public sealed class RunnerCommandTests
{
    private static readonly string Repo = Path.Combine(Path.GetTempPath(), "marstown-tests", "not-a-repo", "MarsTown");

    [Fact]
    public void CodeMetrics_runs_fast_without_html_into_dev_tools()
    {
        var runner = new CodeMetricsRunner(scriptPath: @"C:\Tools\CodeMetrics\code_metrics.py");

        Assert.Equal(
            [@"C:\Tools\CodeMetrics\code_metrics.py", "--repo", Repo, "--out-dir", Path.Combine(Repo, "dev_tools"), "--fast", "--no-html", "--no-open"],
            runner.Arguments(Repo));
    }

    [Fact]
    public void The_default_script_is_beside_the_main_checkout()
    {
        Assert.Equal(
            Path.Combine(Path.GetDirectoryName(Repo)!, "CodeMetrics", "code_metrics.py"),
            new CodeMetricsRunner().ScriptFor(Repo));
    }

    [Fact]
    public async Task A_missing_CodeMetrics_is_a_failure_and_starts_nothing()
    {
        var missing = Path.Combine(Path.GetTempPath(), "marstown-tests", "no-" + Guid.NewGuid().ToString("N"), "code_metrics.py");
        var runner = new CodeMetricsRunner(scriptPath: missing, python: "no-such-python-" + Guid.NewGuid().ToString("N"));

        var result = await runner.RunAsync(Repo, CancellationToken.None);

        Assert.False(result.Ok);
        Assert.Contains("not found", result.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void The_fast_tests_run_without_slow_tests_into_a_trx_file()
    {
        Assert.Equal(
            ["test", "--filter", "Category!=Slow", "--logger", "trx;LogFileName=" + FastTestRunner.TrxName, "--results-directory", @"C:\Temp\r"],
            FastTestRunner.Arguments(@"C:\Temp\r"));
    }
}
