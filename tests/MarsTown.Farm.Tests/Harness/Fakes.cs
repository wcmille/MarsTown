namespace MarsTown.Farm.Tests.Harness;

/// <summary>A CodeMetrics runner that records each call, optionally runs an action (to write a new report), then returns <see cref="Result"/>.</summary>
public sealed class FakeCodeMetricsRunner(List<string>? log = null) : ICodeMetricsRunner
{
    public RunResult Result { get; set; } = RunResult.Success;

    /// <summary>Runs before the result is returned, for example to write a new report folder.</summary>
    public Action? OnRun { get; set; }

    /// <summary>When set, the run waits for it before returning (to hold a run open).</summary>
    public TaskCompletionSource? Gate { get; set; }

    /// <summary>When set, the run throws it.</summary>
    public Exception? Throws { get; set; }

    public int Calls { get; private set; }

    public List<string> Log { get; } = log ?? [];

    public async Task<RunResult> RunAsync(string repoRoot, CancellationToken ct)
    {
        Calls++;
        Log.Add("codemetrics");
        if (Gate is not null)
        {
            await Gate.Task.WaitAsync(ct);
        }

        if (Throws is not null)
        {
            throw Throws;
        }

        OnRun?.Invoke();
        return Result;
    }
}

/// <summary>A fast test runner that returns <see cref="Result"/> and records each call.</summary>
public sealed class FakeFastTestRunner(List<string>? log = null) : IFastTestRunner
{
    public TestRunResult Result { get; set; } = TestRunResult.Ran([]);

    /// <summary>When set, the run throws it.</summary>
    public Exception? Throws { get; set; }

    public int Calls { get; private set; }

    public List<string> Log { get; } = log ?? [];

    public Task<TestRunResult> RunAsync(string repoRoot, CancellationToken ct)
    {
        Calls++;
        Log.Add("tests");
        return Throws is null ? Task.FromResult(Result) : Task.FromException<TestRunResult>(Throws);
    }
}

/// <summary>A permission gate that allows only the actors listed (default: <c>commander</c>).</summary>
public sealed class FakePermissionGate : IPermissionGate
{
    public HashSet<string> Allowed { get; } = new(StringComparer.Ordinal) { "commander" };

    public List<(string Actor, string Action)> Checks { get; } = [];

    public GateResult Check(string actor, string actionId)
    {
        Checks.Add((actor, actionId));
        return Allowed.Contains(actor) ? GateResult.Allow : GateResult.Refuse($"{actor} may not {actionId}");
    }
}

/// <summary>A colony source that returns fixed JSON.</summary>
public sealed class FakeColonySource : IColonySource
{
    public string Json { get; set; } = """{"features":[]}""";

    public int Calls { get; private set; }

    public string DeriveColonyJson(string repoRoot)
    {
        Calls++;
        return Json;
    }
}

/// <summary>Game events kept in a list.</summary>
public sealed class FakeGameEvents(List<string>? log = null) : IGameEvents
{
    public List<GameEvent> Events { get; } = [];

    public List<string> Log { get; } = log ?? [];

    /// <summary>Runs as each event is recorded, to check what exists at that moment.</summary>
    public Action<GameEvent>? OnRecord { get; set; }

    public void Record(GameEvent gameEvent)
    {
        OnRecord?.Invoke(gameEvent);
        Events.Add(gameEvent);
        Log.Add("event:" + gameEvent.Event);
    }

    public List<TestResultEvent> TestResults { get; } = [];

    /// <summary>Runs as a test result event is recorded.</summary>
    public Action? OnTestResult { get; set; }

    public void RecordTestResult(TestResultEvent testResult)
    {
        OnTestResult?.Invoke();
        TestResults.Add(testResult);
        Log.Add("event:test_result");
    }

    public GameEvent? LatestNewDay() =>
        Events.LastOrDefault(e => e.Event is GameEvent.NewDayOk or GameEvent.NewDayFailed);
}

/// <summary>The real reader, logging each read.</summary>
public sealed class RecordingReader(List<string> log) : IReportReader
{
    public int Calls { get; private set; }

    public Report.CodeReport? Read(string reportFolder)
    {
        Calls++;
        log.Add("read");
        return new Report.ReportReader().Read(reportFolder);
    }
}

/// <summary>Tracked tests from a fixed set.</summary>
public sealed class FakeTrackedTests(params string[] tests) : ITrackedTests
{
    public IReadOnlySet<string> TrackedTests() => new HashSet<string>(tests, StringComparer.Ordinal);
}

/// <summary>A lost alien closer that counts its calls, logs them, and can throw.</summary>
public sealed class FakeLostAlienCloser(List<string> log) : ILostAlienCloser
{
    public int Calls { get; private set; }

    public Exception? Throws { get; set; }

    public void Close()
    {
        Calls++;
        log.Add("close");
        if (Throws is not null)
        {
            throw Throws;
        }
    }
}
