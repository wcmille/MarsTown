# Contract: ports of `MarsTown.Farm`

Small interfaces that tests fake. Names are the plan's; shapes are the contract.

```text
ICodeMetricsRunner   Task<RunResult> RunAsync(string repoRoot, CancellationToken ct)
                     RunResult: Ok | Failed(message)
IReportReader        Report? Read(string reportFolder)       // null when there is no report; never throws for missing files
IFastTestRunner      Task<TestRunResult> RunAsync(string repoRoot, CancellationToken ct)
                     TestRunResult: Ran(tests: (name, green|red)[]) | Unreadable(message)
IPermissionGate      GateResult Check(Actor actor, string actionId)     // actionId "start_new_day"; Allowed | Refused(reason)
IColonySource        string DeriveColonyJson(string repoRoot)           // feature 3's colony as JSON
IGameEvents          void Record(GameEvent e)                           // new_day_ok | new_day_failed
                     GameEvent? LatestNewDay()                          // for the stale mark
ITestResults         TestResults? Latest(string repoRoot)               // features 7 and 9 read the last recorded run
IClock               from MarsTown.Store
```

Rules:
- `IPermissionGate` is checked first; a refusal runs nothing, writes nothing, and the refusal event is recorded by the gate (feature 3 FR-012); this feature records no refusal event, so it is never recorded twice.
- `IGameEvents` writes through `ColonyStore.Report` with actor `commander`, agent `MarsTown`, `place_type` `farm`, kind `progress`, and `detail.event` as named; it never changes the template.
- The process runners (`CodeMetricsRunner`, `FastTestRunner`) are the only code that starts programs; they are covered only by `Category=Slow` tests.
- Nothing in this library runs `git commit`, `merge` or `push`.

Public entry points: `NewDay.StartAsync(Actor actor, CancellationToken ct) -> NewDayOutcome`, `NewDay.IsRunning`, `SolCounter.Current(repo)`, `FarmDeriver.Derive(Report?, FarmState, Rect area) -> Farm`, `FarmDrawList.From(Farm)`.
