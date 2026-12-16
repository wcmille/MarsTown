# Implementation Plan: Farm and Sols

**Branch**: not applicable (spec directory `specs/008-farm-and-sols`; no branch per spec) | **Date**: 2026-12-16 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/008-farm-and-sols/spec.md`

## Summary

A new headless library, `MarsTown.Farm`, does everything this feature owns: it reads the CodeMetrics Markdown reports through a small reader (tests fake it), lays the files out as a squarified treemap (plot size = cyclomatic complexity), classifies each plot by line coverage (healthy, struggling, broken, not measured), and produces a draw list of plain shapes (crops versus weeds and cracked glass, so state never rests on color alone). Start new day is one orchestrator, `NewDay`, that checks the permission gate, runs CodeMetrics through a runner interface, re-reads the report, runs the fast tests through a test-runner interface, writes a dated JSON snapshot, and records the outcome as a store event. The sol counter is derived from the snapshot files of the main checkout. Failures leave the old report, mark the farm stale and do not advance the day. Everything is built Red-Green: scenario-harness tests first, with fakes for the CodeMetrics runner, the report reader, the test runner and the clock, so no test runs the real tools.

## Technical Context

**Language/Version**: C# 14 on .NET 10 (`net10.0`).

**Primary Dependencies**: `MarsTown.Store` (feature 2: `IClock`, `RepositoryLocator`, `ColonyStore.Report`); `System.Text.Json` (framework). No new packages. Drawing the draw list to a screen or PNG uses feature 4's renderer (MonoGame.Framework.DesktopGL 3.8.6.1, approved and cached); this feature adds no MonoGame reference of its own.

**Storage**: Snapshot files `snapshots/sol-NNNN.json` at the repository root (fixed path, uncommitted; Picard commits). Game events (day started, day failed, messages) go to the colony store as events. No other state.

**Testing**: xUnit, the scenario harness from feature 2 (`FixtureRepo`, `JsonAssert`, `TestClock`) extended with a fake report directory, a fake CodeMetrics runner and a fake test runner. The real CodeMetrics run and the real `dotnet test` run are `Category=Slow` tests only, and are not part of the fast suite.

**Target Platform**: Windows 10/11 desktop (constitution II).

**Project Type**: Headless library `src/MarsTown.Farm` plus tests. No `marstown` subcommand is added; the Start new day button lives in feature 6's desk and calls the library.

**Performance Goals**: the treemap for the 40 hotspot files plus the not-measured list lays out in well under a second (no timing test is written; SC has no number).

**Constraints**: Never commits, merges or pushes (FR-012); never includes CodeMetrics code (FR-011); the game stays usable while a run is in progress (the run is asynchronous and cancellable); American spelling.

**Scale/Scope**: one repository; reports of at most the 40 riskiest files plus the not-measured list; one snapshot per day.

## Constitution Check

| Principle | Check | Result |
|---|---|---|
| I. Gamified visualizer of building software | The farm shows code health as a game place; sols are the game's clock | Pass |
| II. Windows desktop app in C# | C#/.NET 10 library; Windows paths only | Pass |
| III. Red-Green TDD (non-negotiable) | Every task list entry puts the failing test and a "run, see red" step before the code (see Red-Green order) | Pass |
| IV. Markdown is definitive | The farm's look is shapes drawn by code, defined by the style guide when it exists; this feature reads CodeMetrics Markdown, never its HTML. No new docs tree page is owed here | Pass |

Post-design re-check: pass. One new project (`MarsTown.Farm`) and its test project, justified below; Complexity Tracking is empty.

## Decided thresholds and run details (moved from the spec)

These are constants in one file, `FarmSettings.cs`. Changing one changes only the scenarios that use it.

- **Coverage states (FR-017)**: line coverage below 50 percent is low (broken); 50 percent up to but not including 80 percent is in between (struggling); 80 percent and above is high (healthy). No figure, `n/a`, or listed under "Not measured" is not measured (FR-005, FR-015).
- **Report files read**: `summary.md` (run date, commit, STALE line) and `hotspots.md` (the 40 riskiest files with LOC, cx, `br%`, `line%`, `fast%`, and the "Not measured" table with `file`, `cx`, `LOC`, `churn`, `why`). Only the Markdown is read; `index.html` is never opened.
- **Report location**: `<repo>\dev_tools\` (the folder CodeMetrics writes when it exists); in a worktree without one, the main checkout's `dev_tools`.
- **Staleness (spec assumption)**: a report is stale when `summary.md` carries the line flagged `STALE (>= 30 commits)` (CodeMetrics' own 30-commit rule), or when its run date is more than 7 days before the clock's today. A failed Start new day also marks the farm stale until the next success (US3). No report at all is empty, not stale.
- **CodeMetrics run**: `py ..\CodeMetrics\code_metrics.py --repo <repo root> --out-dir <repo>\dev_tools --fast --no-html --no-open` (`..\CodeMetrics` is resolved from the main checkout; CodeMetrics is a separate program and none of its code is included). `--no-html` skips the plots and `index.html`, about 20 of 21 minutes of a full run. Exit code 0 is success; anything else, a missing program or a timeout (30 minutes) is failure.
- **Fast tests run**: `dotnet test --filter "Category!=Slow" --logger "trx;LogFileName=<temp>"` in the repository root; the TRX file is parsed into one result per test (red or green). A run that produces no readable TRX is "unreadable".
- **Treemap**: squarified layout inside the farm area (a rectangle given by the UI), files sorted by complexity descending then path, so the same report gives the same farm (SC-001). Weight is the file's cyclomatic complexity; a file with zero or missing complexity gets weight 1 and the label "no complexity". Plots under 1 percent of the total weight are grouped into one plot labeled "N small files" so a very large report still fits and stays readable; the group is colored by its worst member's state.
- **Farm position on the map** (developer decision 2026-12-16, docs/style-guide/map.md "Growth directions"): the farm stands up and left of the buildings on screen and grows up and left. `Layout.FarmTile` is (-6, 4) in Watney coordinates (data core (0, 0); (-6, -2) before 2026-12-16), 4 tiles square; its near edge is fixed at tx -2, so a larger farm grows toward smaller tx. Developer decision 2026-12-16: the farm may also grow down and left (toward larger ty), up to the same down-and-left distance as the buildings. Nothing is enlarged yet. If it is, what changes here: `Layout.FarmTile`/`Layout.FarmSize` (a larger square, or width and height), `FarmPoint` and the farm object's footprint and depth in `SceneBuilder.Farm.cs`, the no-overlap layout tests, and the farm golden image (a new candidate for the developer's approval; the approved image is not edited). The treemap itself already fits any rectangle. (screen x = (tx - ty) * 32, y = (tx + ty) * 16). It spans ty 4 to 8, clear of the house row and the buildings, and takes no bearing from the data core (which moves to the house row). The "not measured" note sits at the plot's far corner so it overlaps no file name.
- **Gone files**: a report file that no longer exists in the repo gets no plot; it is listed under `gone_files` in the snapshot.
- **Sol numbering**: starts at 1. Counter = highest `sol-NNNN.json` number in the main checkout's `snapshots` folder (FR-013). The number of the next day is one more than the highest in the main checkout's and the current worktree's copies (so a worktree never reuses a number it already wrote; see research R7).

## Red-Green order (binding on tasks.md)

Every task list MUST put the test task before its code task, with a "run, see red for the right reason" step between. A test that is red only because a type or member does not exist does not count: give each test a stub that compiles and returns a wrong answer, then see the assertion fail.

1. **Harness extension**: fake report folder builder, fake runners, one failing scenario (US1.1).
2. **US1 farm shows code health**: report reader tests (summary and hotspots tables, not-measured table, `n/a`), plot sizing, coverage states, not-measured, treemap, draw list differences, grouping, gone files; then the golden image (needs feature 4's renderer and the developer's approved mockup).
3. **US2 start a new day**: first day is sol 1, sol 3 to 4, test run recorded (red and green, unreadable), permission refusal, double press ignored, snapshot write failure.
4. **US3 failed run**: failing runner, no report, stale by age and flag, recovery.
5. **US4 snapshots**: three days, failed day gap, no git write commands, main checkout counter.
6. **Cross-cutting**: scenario with the real store (events recorded), and the slow real-tool tests (owed, not in the fast suite).

## Project Structure

### Documentation (this feature)

```text
specs/008-farm-and-sols/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── ports.md            # interfaces to the report reader, runners, gate, colony source, game events
│   └── snapshot-v1.md      # snapshot file format
└── tasks.md
```

### Source Code (repository root)

```text
src/
└── MarsTown.Farm/                  # headless library (references MarsTown.Store, MarsTown.Colony for the adapters, MarsTown.Scene for the farm layer)
    ├── FarmSettings.cs             # the constants above
    ├── Report/                     # ReportReader (Markdown tables), Report, ReportFile
    ├── Plots/                      # PlotState, Plot, Treemap, FarmDeriver, FarmDrawList, FarmLayers (folder renamed from Farm/: a namespace may not repeat the library name)
    ├── Sols/                       # SnapshotStore, SolCounter, MainCheckout
    ├── Days/                       # NewDay orchestrator, outcomes, FarmNow, StoreGameEvents (folder renamed from NewDay/: a namespace may not share its class name)
    └── Runners/                    # CodeMetricsRunner (process), FastTestRunner (process + TRX parser)
tests/
└── MarsTown.Farm.Tests/
    ├── Harness/                    # FakeReportFolder, FakeRunners, uses Store.Tests harness types
    └── Scenarios/                  # US1..US4
```

**Structure Decision**: One library for the farm and sols because the draw list, treemap, snapshots and the Start new day orchestrator change together and share the report types; one test project beside it. The library does not reference MonoGame, so it stays headless and fast to test; feature 4's renderer draws the draw list. The harness types in `MarsTown.Store.Tests/Harness` are shared by a project reference to the test project (or moved to a small shared test-support project if feature 3 creates one; whichever exists first wins).

FR-014 (the farm is Wright's workplace type) needs no code here: the farm place is in feature 3's registry and Wright's presence is feature 5's.

## Interfaces with other features

- **Feature 2 (store)**: `IClock`, `RepositoryLocator` (common dir, so the main checkout is the parent of the common directory) and `ColonyStore.Report` for game events (see [contracts/ports.md](contracts/ports.md)). The store's template v1 is not changed: the game's events are `progress` or `done` reports by the reserved agent name `MarsTown`, `place_type` `farm`, with a free `detail` object (research R5).
- **Feature 3 (model)**: supplies the colony JSON (`IColonySource`), the permission table (`IPermissionGate`, action id `start-new-day`) and the farm place. This plan names those two ports and builds against fakes; the adapters to feature 3's real types are the last tasks and are blocked until feature 3 is built.
- **Feature 4 (UI)**: draws the draw list and renders golden images; shows the farm state labels and the messages.
- **Feature 6 (desk)**: calls `NewDay.StartAsync(actor)`.
- **Features 7, 9**: read the recorded test results through `ITestResults.Latest()` (see ports).
- **Feature 13**: reads `snapshots/sol-NNNN.json` ([contracts/snapshot-v1.md](contracts/snapshot-v1.md)).

## Complexity Tracking

No constitution violations. Empty.

- **Steps that later features join** (optional, ports.md): after the fast tests and before the snapshot, `NewDay` records a template v2 `test_result` event (agent `MarsTown`, red and green results of tracked tests only) and then calls feature 009's `LostAlienCloser`; tasks T034 to T037. Build order is unchanged: the day works without them.
