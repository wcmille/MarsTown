# Contract: ports of `MarsTown.Farm`

Small interfaces that tests fake. Names are the plan's; shapes are the contract.

```text
ICodeMetricsRunner   Task<RunResult> RunAsync(string repoRoot, CancellationToken ct)
                     RunResult: Ok | Failed(message)
IReportReader        Report? Read(string reportFolder)       // null when there is no report; never throws for missing files
IFastTestRunner      Task<TestRunResult> RunAsync(string repoRoot, CancellationToken ct)
                     TestRunResult: Ran(tests: (name, green|red)[]) | Unreadable(message)
IPermissionGate      GateResult Check(string actor, string actionId)    // actor as feature 3 names it (commander, watney, agent); actionId "start-new-day"; Allowed | Refused(reason)
IColonySource        string DeriveColonyJson(string repoRoot)           // feature 3's colony as JSON
IGameEvents          void Record(GameEvent e)                           // new_day_ok | new_day_failed
                     GameEvent? LatestNewDay()                          // for the stale mark
                     void RecordTestResult(TestResultEvent e)           // optional template v2 step (below)
ITrackedTests        IReadOnlySet<string> TrackedTests()                // feature 009's AlienColony.TrackedTests; optional
ILostAlienCloser     void Close()                                       // feature 009's LostAlienCloser; the adapter holds the store; optional
ITestResults         TestResults? Latest(string repoRoot)               // features 7 and 9 read the last recorded run
IClock               from MarsTown.Store
```

Rules:
- `IPermissionGate` is checked first; a refusal runs nothing, writes nothing, and the refusal event is recorded by the gate (feature 3 FR-012); this feature records no refusal event, so it is never recorded twice.
- `IGameEvents` writes through `ColonyStore.Report` with `template_version` 2, actor `commander`, agent `MarsTown`, `place_type` `farm`, kind `progress`, and `detail.event` as named; it never changes the template. (Version 2 because actor `commander` with agent `MarsTown` is a v2 rule.)
- The actor is a string, not a type: feature 3 owns `Actor`, and `PermissionGateAdapter` passes the string to its `ActionService` (decided 2026-12-16).
- The process runners (`CodeMetricsRunner`, `FastTestRunner`) are the only code that starts programs; they are covered only by `Category=Slow` tests.
- Nothing in this library runs `git commit`, `merge` or `push`.

Public entry points: `NewDay.StartAsync(string actor, CancellationToken ct) -> NewDayOutcome`, `NewDay.CurrentFarm()`, `FarmNow.Read(...)` (read only, for the map), `FarmLayers.From(FarmView)` (004's `FarmLayer`), `NewDay.IsRunning`, `SolCounter.Current(repo)`, `FarmDeriver.Derive(Report?, FarmState, Rect area) -> Farm`, `FarmDrawList.From(Farm)`.

## Steps that later features join (added by the 2026-12-16 reconciliation)

- After the fast tests run and before the snapshot is written, `NewDay` also records the run as one `test_result` event (template v2, [002 template-v2.md](../../002-colony-store/contracts/template-v2.md) 4.2): `source` `game`, `outcome` `ok` or `unreadable`, `sol`, every red result, and the green results of tests that have an active alien (feature 009 supplies that list as `AlienColony.TrackedTests`; every red changed by 009 T019, research R13). At most `NewDay.MaxRecordedResults` (200) results, tracked ones first kept, and no name over 256 characters; a capped run adds a message. Actor `commander`, agent `MarsTown`. This is owed once 002's template v2 block and 009 exist; until then `ITestResults` alone carries the result.
- After that event, `NewDay` calls feature 009's `LostAlienCloser.Close()` through `LostAlienCloserAdapter` (the store is the closer's constructor argument, 009 R7). Both are optional steps, so 008 builds and ships without them.
- `ITestResults.Latest(repoRoot)` is the one in-process test result source. Feature 007's `IGameTestResults` is an adapter over it; feature 009 reads the `test_result` events.
- Game events keep agent name `MarsTown` (a reserved name, [002 template-v2.md](../../002-colony-store/contracts/template-v2.md) section 5).
