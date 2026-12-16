namespace MarsTown.Farm.Runners;

/// <summary>
/// Runs the project's fast tests (the game's own test run, FR-016): <c>dotnet test --filter "Category!=Slow"</c>
/// with a TRX logger into a temp folder, then parses the TRX. No readable TRX is an unreadable run; failing tests
/// make <c>dotnet test</c> exit nonzero, so the exit code is not used.
/// </summary>
public sealed class FastTestRunner(string dotnet = "dotnet", TimeSpan? timeout = null) : IFastTestRunner
{
    public const string TrxName = "marstown-game.trx";

    public string Dotnet { get; } = dotnet;

    public TimeSpan Timeout { get; } = timeout ?? FarmSettings.CodeMetricsTimeout;

    /// <summary>The arguments after <c>dotnet</c>.</summary>
    public static IReadOnlyList<string> Arguments(string resultsFolder) =>
        ["test", "--filter", "Category!=Slow", "--logger", "trx;LogFileName=" + TrxName, "--results-directory", resultsFolder];

    public async Task<TestRunResult> RunAsync(string repoRoot, CancellationToken ct)
    {
        var results = Path.Combine(Path.GetTempPath(), "marstown-game-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(results);
        try
        {
            var end = await ProcessRun.RunAsync(Dotnet, Arguments(results), repoRoot, Timeout, ct);
            if (end.StartError is { } error)
            {
                return TestRunResult.Unreadable(error);
            }

            if (end.TimedOut)
            {
                return TestRunResult.Unreadable($"the test run timed out after {Timeout.TotalMinutes:0.#} minutes");
            }

            var trx = Path.Combine(results, TrxName);
            return File.Exists(trx)
                ? TrxParser.Parse(await File.ReadAllTextAsync(trx, ct))
                : TestRunResult.Unreadable($"dotnet test wrote no results (exit code {end.ExitCode})");
        }
        finally
        {
            try
            {
                Directory.Delete(results, recursive: true);
            }
            catch (IOException)
            {
                // Left for the temp folder cleanup.
            }
        }
    }
}
