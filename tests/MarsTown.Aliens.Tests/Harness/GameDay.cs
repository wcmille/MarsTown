using MarsTown.Farm;
using MarsTown.Farm.Adapters;
using MarsTown.Farm.Days;
using MarsTown.Farm.Plots;
using MarsTown.Farm.Report;

namespace MarsTown.Aliens.Tests.Harness;

/// <summary>
/// 008's Start new day on <see cref="AlienStore"/>'s worktree W1 with the real store, the real adapters to this feature,
/// and fakes for CodeMetrics, the report, the test run, the gate and the colony. The folder is not a git repository.
/// </summary>
public sealed class GameDay
{
    private readonly AlienStore store;
    private readonly FakeTests tests = new();
    private readonly FakeCodeMetrics codeMetrics = new();
    private readonly FakeGate gate = new();

    public GameDay(AlienStore store)
    {
        this.store = store;
        Directory.CreateDirectory(store.Worktree().WorktreePath);
    }

    /// <summary>The game's test run of the next day: red and green results, or unreadable when null.</summary>
    public IReadOnlyList<TestOutcome>? NextRun { get => tests.Next; set => tests.Next = value; }

    public bool CodeMetricsFails { get => codeMetrics.Fails; set => codeMetrics.Fails = value; }

    public bool Refused { get => gate.Refuses; set => gate.Refuses = value; }

    public async Task<NewDayOutcome> Start()
    {
        store.Clock.Advance(TimeSpan.FromSeconds(1));
        var db = store.Store();
        var day = new NewDay(
            store.Worktree().WorktreePath,
            new NewDayPorts(codeMetrics, new FakeReader(), tests, gate, new FakeColony(), new StoreGameEvents(db), store.Clock)
            {
                Tracked = new TrackedTestsAdapter(db),
                Closer = new LostAlienCloserAdapter(db, store.Clock),
            },
            new PlotRect(0, 0, 300, 200),
            _ => true);
        return await day.StartAsync("commander", CancellationToken.None);
    }

    public static TestOutcome Red(string name) => new(name, TestColor.Red);

    public static TestOutcome Green(string name) => new(name, TestColor.Green);

    private sealed class FakeTests : IFastTestRunner
    {
        public IReadOnlyList<TestOutcome>? Next { get; set; } = [];

        public Task<TestRunResult> RunAsync(string repoRoot, CancellationToken ct) =>
            Task.FromResult(Next is { } run ? TestRunResult.Ran(run) : TestRunResult.Unreadable("no TRX file"));
    }

    private sealed class FakeCodeMetrics : ICodeMetricsRunner
    {
        public bool Fails { get; set; }

        public Task<RunResult> RunAsync(string repoRoot, CancellationToken ct) =>
            Task.FromResult(Fails ? RunResult.Failure("exit code 1") : RunResult.Success);
    }

    private sealed class FakeReader : IReportReader
    {
        public CodeReport? Read(string reportFolder) => new(new DateTime(2026, 12, 16, 9, 0, 0, DateTimeKind.Utc), "abc1234", false, [], []);
    }

    private sealed class FakeGate : IPermissionGate
    {
        public bool Refuses { get; set; }

        public GateResult Check(string actor, string actionId) => Refuses ? GateResult.Refuse("not allowed") : GateResult.Allow;
    }

    private sealed class FakeColony : IColonySource
    {
        public string DeriveColonyJson(string repoRoot) => "{}";
    }
}
