using System.Text.Json;
using MarsTown.Farm.Plots;
using MarsTown.Farm.Report;
using MarsTown.Farm.Sols;
using MarsTown.Store;

namespace MarsTown.Farm.Days;

/// <summary>The ports Start new day uses; tests fake every one.</summary>
public sealed record NewDayPorts(
    ICodeMetricsRunner CodeMetrics,
    IReportReader Reader,
    IFastTestRunner Tests,
    IPermissionGate Gate,
    IColonySource Colony,
    IGameEvents Events,
    IClock Clock)
{
    /// <summary>Feature 009's tracked tests; without it no <c>test_result</c> event is recorded.</summary>
    public ITrackedTests? Tracked { get; init; }

    /// <summary>Feature 009's lost alien closer; without it nothing is closed.</summary>
    public ILostAlienCloser? Closer { get; init; }
}

/// <summary>
/// Start new day (FR-007): check the gate, run CodeMetrics, re-read the report, run the fast tests, write the
/// snapshot, advance the sol. Failures change nothing but the stale mark and the messages (FR-008).
/// </summary>
public sealed class NewDay(string repoRoot, NewDayPorts ports, PlotRect farmArea, Func<string, bool>? fileExists = null)
{
    /// <summary>The most results one <c>test_result</c> event carries, so it stays under the store's 64 KiB report limit.</summary>
    public const int MaxRecordedResults = 200;

    /// <summary>The longest test name the store accepts in a result (template v2 section 4.2).</summary>
    public const int MaxTestNameLength = 256;

    /// <summary>The bytes of a red result beside its name: <c>{"test":"","result":"red"},</c>.</summary>
    private const int RedOverheadBytes = 32;

    /// <summary>The bytes of a green result beside its name: <c>{"test":"","result":"green","commit":"..."},</c> with a 64-character commit.</summary>
    private const int GreenOverheadBytes = 112;

    /// <summary>The bytes the results may take, leaving room in the store's report limit for the rest of the event.</summary>
    private const int ResultsByteBudget = ReportTemplate.MaxReportBytes - 2048;

    private readonly Func<string, bool> exists = fileExists ?? (path => File.Exists(Path.Combine(repoRoot, path)));
    private int running;

    /// <summary>True while a day runs, for the "run in progress" display.</summary>
    public bool IsRunning => Volatile.Read(ref running) == 1;

    /// <summary>
    /// The CodeMetrics report folder: checks <c>dev_tools</c> then <c>metrics</c> for <c>summary.md</c> in the worktree,
    /// then the main checkout when the worktree has none.
    /// </summary>
    public static string ReportFolder(string repoRoot)
    {
        var found = FindReportFolder(repoRoot);
        if (found is not null)
        {
            return found;
        }

        var main = MainCheckout.Root(repoRoot);
        if (!string.Equals(main, repoRoot, StringComparison.OrdinalIgnoreCase))
        {
            var mainFound = FindReportFolder(main);
            if (mainFound is not null)
            {
                return mainFound;
            }
        }

        var own = Path.Combine(repoRoot, FarmSettings.ReportFolder);
        return Directory.Exists(own) ? own : Path.Combine(main, FarmSettings.ReportFolder);
    }

    private static string? FindReportFolder(string root) =>
        WithSummary(Path.Combine(root, FarmSettings.ReportFolder)) ?? WithSummary(Path.Combine(root, FarmSettings.FallbackReportFolder));

    /// <summary><paramref name="folder"/> when it holds a <c>summary.md</c>; otherwise null.</summary>
    private static string? WithSummary(string folder) => File.Exists(Path.Combine(folder, "summary.md")) ? folder : null;

    /// <summary>
    /// The farm as it stands: the current report, stale when it is flagged or old or the last Start new day failed,
    /// empty when there is no report. Never throws for a missing report (FR-009).
    /// </summary>
    public FarmView CurrentFarm() => FarmNow.Read(repoRoot, ports.Reader, ports.Events, ports.Clock, farmArea, exists);

    public async Task<NewDayOutcome> StartAsync(string actor, CancellationToken ct)
    {
        var gate = ports.Gate.Check(actor, FarmSettings.StartNewDayAction);
        if (!gate.Allowed)
        {
            return new NewDayOutcome(NewDayResult.Refused, null, [gate.Reason ?? $"{actor} may not start a new day"]);
        }

        if (Interlocked.CompareExchange(ref running, 1, 0) != 0)
        {
            return new NewDayOutcome(NewDayResult.AlreadyRunning, null, ["A new day is already running."]);
        }

        try
        {
            return await RunAsync(ct);
        }
        finally
        {
            Volatile.Write(ref running, 0);
        }
    }

    private async Task<NewDayOutcome> RunAsync(CancellationToken ct)
    {
        var run = await RunCodeMetricsAsync(ct);
        var report = run.Ok ? ports.Reader.Read(ReportFolder(repoRoot)) : null;
        if (report is null)
        {
            var reason = run.Ok ? "CodeMetrics wrote no report" : run.Message ?? "CodeMetrics failed";
            return Fail(NewDayResult.FailedCodeMetrics, $"The CodeMetrics run failed; the day did not advance: {reason}", reason);
        }

        var messages = new List<string>();
        var tests = await RunTestsAsync(ct);
        if (!tests.Readable)
        {
            messages.Add($"The test run failed; results are unreadable: {tests.Message}");
        }

        var sol = SolCounter.Next(repoRoot);
        RecordTestResult(sol, tests, messages);
        CloseLostAliens(messages);
        var today = DateOnly.FromDateTime(ports.Clock.UtcNow.UtcDateTime);
        var farm = FarmDeriver.Derive(report, FarmDeriver.FarmStateOf(report, today), farmArea, exists);
        try
        {
            SnapshotStore.Write(repoRoot, new Snapshot(sol, today, ports.Colony.DeriveColonyJson(repoRoot), farm, tests));
        }
        catch (SnapshotWriteException e)
        {
            return Fail(NewDayResult.SnapshotWriteFailed, $"The snapshot could not be written; the day did not advance: {e.Message}", e.Message, messages);
        }

        var line = $"Sol {sol} begins.";
        ports.Events.Record(new GameEvent(GameEvent.NewDayOk, sol, null, line));
        messages.Insert(0, line);
        return new NewDayOutcome(NewDayResult.StartedOk, sol, messages);
    }

    /// <summary>
    /// The optional template v2 step (Phase 10): one <c>test_result</c> event with every red result and the green
    /// results of the tracked tests (009 research R13), in run order. Names the store cannot hold are left out, and
    /// untracked reds beyond <see cref="MaxRecordedResults"/>, and any result past the store's report limit, are
    /// dropped with a message. A store that still refuses the event is a message too (FR-008).
    /// </summary>
    private void RecordTestResult(int sol, TestRunResult tests, List<string> messages)
    {
        if (ports.Tracked is null)
        {
            return;
        }

        var tracked = ports.Tracked.TrackedTests();
        var eligible = tests.Readable
            ? tests.Tests.Where(t => t.Name.Length <= MaxTestNameLength && (t.Outcome == TestColor.Red || tracked.Contains(t.Name))).ToList()
            : [];

        // Tracked results first, then untracked reds in run order, while the count and the bytes allow; chosen by
        // position, so two results of one name are counted twice.
        var chosen = new bool[eligible.Count];
        var count = 0;
        var bytes = 0;
        foreach (var trackedPass in new[] { true, false })
        {
            for (var i = 0; i < eligible.Count; i++)
            {
                var size = ResultBytes(eligible[i]);
                if (tracked.Contains(eligible[i].Name) == trackedPass && (trackedPass || count < MaxRecordedResults) && bytes + size <= ResultsByteBudget)
                {
                    chosen[i] = true;
                    count++;
                    bytes += size;
                }
            }
        }

        var results = eligible.Where((_, i) => chosen[i]).ToList();
        if (results.Count < eligible.Count)
        {
            messages.Add($"The test run had more red tests than one event holds; {results.Count} of {eligible.Count} results were recorded.");
        }

        try
        {
            ports.Events.RecordTestResult(new TestResultEvent(sol, tests.Readable, results));
        }
        catch (InvalidOperationException e)
        {
            messages.Add($"The test results could not be recorded: {e.Message}");
        }
    }

    /// <summary>
    /// The most bytes one result can take in the stored event: the name as JSON writes it (a character outside ASCII
    /// becomes a six-byte escape) plus the result's other fields and, for a green, a fix commit of up to 64 characters.
    /// </summary>
    private static int ResultBytes(TestOutcome result) =>
        JsonEncodedText.Encode(result.Name).EncodedUtf8Bytes.Length + (result.Outcome == TestColor.Red ? RedOverheadBytes : GreenOverheadBytes);

    /// <summary>The optional step after the test result (Phase 10): feature 009 closes lost aliens; a failure is only a message.</summary>
    private void CloseLostAliens(List<string> messages)
    {
        try
        {
            ports.Closer?.Close();
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            messages.Add($"Closing lost aliens failed: {e.Message}");
        }
    }

    private NewDayOutcome Fail(NewDayResult result, string line, string reason, List<string>? earlier = null)
    {
        ports.Events.Record(new GameEvent(GameEvent.NewDayFailed, null, reason, line));
        return new NewDayOutcome(result, null, [.. earlier ?? [], line]);
    }

    /// <summary>The CodeMetrics run; a throw, a timeout or a cancel is a failure, never an error.</summary>
    private Task<RunResult> RunCodeMetricsAsync(CancellationToken ct) =>
        Guarded(() => ports.CodeMetrics.RunAsync(repoRoot, ct), RunResult.Failure);

    /// <summary>The game's test run; a throw is an unreadable run (FR-016).</summary>
    private Task<TestRunResult> RunTestsAsync(CancellationToken ct) =>
        Guarded(() => ports.Tests.RunAsync(repoRoot, ct), TestRunResult.Unreadable);

    /// <summary>The answer of <paramref name="run"/>; any throw but running out of memory becomes <paramref name="failed"/> of its message.</summary>
    private static async Task<T> Guarded<T>(Func<Task<T>> run, Func<string, T> failed)
    {
        try
        {
            return await run();
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            return failed(e.Message);
        }
    }
}
