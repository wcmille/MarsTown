namespace MarsTown.Farm.Tests.Harness;

/// <summary>A CodeMetrics runner that records each call, optionally runs an action (to write a new report), then returns <see cref="Result"/>.</summary>
public sealed class FakeCodeMetricsRunner : ICodeMetricsRunner
{
    public RunResult Result { get; set; } = RunResult.Success;

    /// <summary>Runs before the result is returned, for example to write a new report folder.</summary>
    public Action? OnRun { get; set; }

    /// <summary>When set, the run waits for it before returning (to hold a run open).</summary>
    public TaskCompletionSource? Gate { get; set; }

    /// <summary>When set, the run throws it.</summary>
    public Exception? Throws { get; set; }

    public int Calls { get; private set; }

    public List<string> Log { get; } = [];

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

    public int Calls { get; private set; }

    public List<string> Log { get; } = log ?? [];

    public Task<TestRunResult> RunAsync(string repoRoot, CancellationToken ct)
    {
        Calls++;
        Log.Add("tests");
        return Task.FromResult(Result);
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
public sealed class FakeGameEvents : IGameEvents
{
    public List<GameEvent> Events { get; } = [];

    public void Record(GameEvent gameEvent) => Events.Add(gameEvent);

    public GameEvent? LatestNewDay() =>
        Events.LastOrDefault(e => e.Event is GameEvent.NewDayOk or GameEvent.NewDayFailed);
}
