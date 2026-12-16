using MarsTown.Farm.Report;

namespace MarsTown.Farm;

/// <summary>Runs CodeMetrics (contracts/ports.md). Only <c>CodeMetricsRunner</c> starts the real program.</summary>
public interface ICodeMetricsRunner
{
    Task<RunResult> RunAsync(string repoRoot, CancellationToken ct);
}

/// <summary>Reads the CodeMetrics Markdown reports of a folder; null when there is no report, never throws for missing files.</summary>
public interface IReportReader
{
    CodeReport? Read(string reportFolder);
}

/// <summary>Runs the project's fast tests: the game's own test run (FR-016).</summary>
public interface IFastTestRunner
{
    Task<TestRunResult> RunAsync(string repoRoot, CancellationToken ct);
}

/// <summary>
/// Feature 3's permission table, checked first. <paramref name="actor"/> is the actor as feature 3 names it
/// (<c>commander</c>, <c>watney</c>, or an agent); the gate, not this feature, records a refusal.
/// </summary>
public interface IPermissionGate
{
    GateResult Check(string actor, string actionId);
}

/// <summary>Feature 3's derived colony as JSON; this feature does not interpret it.</summary>
public interface IColonySource
{
    string DeriveColonyJson(string repoRoot);
}

/// <summary>Start new day outcomes as store events (research R5).</summary>
public interface IGameEvents
{
    void Record(GameEvent gameEvent);

    /// <summary>The latest <c>new_day_ok</c> or <c>new_day_failed</c> event, for the stale mark.</summary>
    GameEvent? LatestNewDay();

    /// <summary>Records the game's test run as one <c>test_result</c> event (template v2 section 4.2).</summary>
    void RecordTestResult(TestResultEvent testResult);
}

/// <summary>The tests that have an active alien (feature 009's <c>AlienColony.TrackedTests</c>).</summary>
public interface ITrackedTests
{
    IReadOnlySet<string> TrackedTests();
}

/// <summary>Feature 009's <c>LostAlienCloser</c>: closes open aliens whose test is gone, after the game's test run.</summary>
public interface ILostAlienCloser
{
    void Close();
}

/// <summary>
/// The folder's HEAD commit and whether its working tree is clean (009 US6, decision D14), read-only; null when it
/// cannot be read. The game's green results carry the commit only when the folder is clean.
/// </summary>
public interface IGitHead
{
    GitHead? Read();
}

/// <summary>A HEAD commit and whether the working tree has no changes.</summary>
public sealed record GitHead(string Commit, bool Clean);

/// <summary>A game test run as a <c>test_result</c> event: the sol, readable or not, and the tracked tests' results.</summary>
public sealed record TestResultEvent(int Sol, bool Readable, IReadOnlyList<TestOutcome> Results);

/// <summary>The last recorded game test run; features 7 and 9 read it.</summary>
public interface ITestResults
{
    TestResults? Latest(string repoRoot);
}

/// <summary>The outcome of a CodeMetrics run.</summary>
public sealed record RunResult(bool Ok, string? Message)
{
    public static RunResult Success { get; } = new(true, null);

    public static RunResult Failure(string message) => new(false, message);
}

/// <summary>Green or red for one test.</summary>
public enum TestColor
{
    Green,
    Red,
}

/// <summary>One test's result in a run.</summary>
public sealed record TestOutcome(string Name, TestColor Outcome);

/// <summary>The outcome of the game's test run: the results, or unreadable with a message.</summary>
public sealed record TestRunResult(bool Readable, IReadOnlyList<TestOutcome> Tests, string? Message)
{
    public static TestRunResult Ran(IReadOnlyList<TestOutcome> tests) => new(true, tests, null);

    public static TestRunResult Unreadable(string message) => new(false, [], message);
}

/// <summary>Allowed, or refused with the gate's reason.</summary>
public sealed record GateResult(bool Allowed, string? Reason)
{
    public static GateResult Allow { get; } = new(true, null);

    public static GateResult Refuse(string reason) => new(false, reason);
}

/// <summary>A Start new day event: <see cref="NewDayOk"/> or <see cref="NewDayFailed"/>, with the sol and a reason.</summary>
public sealed record GameEvent(string Event, int? Sol, string? Reason, string Message)
{
    public const string NewDayOk = "new_day_ok";

    public const string NewDayFailed = "new_day_failed";
}

/// <summary>A recorded game test run as of a sol: <c>ran</c> with results, or <c>unreadable</c> with none.</summary>
public sealed record TestResults(int Sol, string Date, string Status, IReadOnlyList<TestOutcome> Results)
{
    public const string Ran = "ran";

    public const string UnreadableStatus = "unreadable";

    public bool Unreadable => Status == UnreadableStatus;
}
