using MarsTown.Farm.Sols;

namespace MarsTown.Farm.Runners;

/// <summary>
/// Runs CodeMetrics as a separate program (FR-011): <c>py ..\CodeMetrics\code_metrics.py --repo R --out-dir R\dev_tools
/// --fast --no-html --no-open</c>, <c>..\CodeMetrics</c> resolved beside the main checkout. Exit code 0 is success;
/// anything else, a missing program or the timeout is a failure.
/// </summary>
public sealed class CodeMetricsRunner(string? scriptPath = null, string python = "py", TimeSpan? timeout = null) : ICodeMetricsRunner
{
    public string Python { get; } = python;

    public TimeSpan Timeout { get; } = timeout ?? FarmSettings.CodeMetricsTimeout;

    /// <summary>The script: the one given, else <c>CodeMetrics\code_metrics.py</c> beside the main checkout.</summary>
    public string ScriptFor(string repoRoot) =>
        scriptPath ?? Path.Combine(Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(MainCheckout.Root(repoRoot))) ?? repoRoot, "CodeMetrics", "code_metrics.py");

    /// <summary>The arguments after the interpreter.</summary>
    public IReadOnlyList<string> Arguments(string repoRoot) =>
        [ScriptFor(repoRoot), "--repo", repoRoot, "--out-dir", Path.Combine(repoRoot, FarmSettings.ReportFolder), "--fast", "--no-html", "--no-open"];

    public async Task<RunResult> RunAsync(string repoRoot, CancellationToken ct)
    {
        var script = ScriptFor(repoRoot);
        if (!File.Exists(script))
        {
            return RunResult.Failure($"CodeMetrics not found at {script}");
        }

        var end = await ProcessRun.RunAsync(Python, Arguments(repoRoot), repoRoot, Timeout, ct);
        return end switch
        {
            { StartError: { } error } => RunResult.Failure(error),
            { TimedOut: true } => RunResult.Failure($"CodeMetrics timed out after {Timeout.TotalMinutes:0.#} minutes"),
            { ExitCode: 0 } => RunResult.Success,
            _ => RunResult.Failure($"CodeMetrics exited with code {end.ExitCode}"),
        };
    }
}
