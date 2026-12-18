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

**Project Type**: Headless library `src/MarsTown.Farm` plus tests. No `marstown` subcommand is added; the Start new day button lives in feature 6's desk and calls the library. The button's run also calls 003's status sync (`GameStatusSync.Run`, 003 FR-014 amended 2026-12-16) once after the gate allows the day, whatever CodeMetrics does; its result never changes the day's outcome (T031).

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
- **Farm position on the map** (developer decision 2026-12-16, docs/style-guide/map.md "Growth directions"): the farm stands up and left of the buildings on screen and grows up and left. `Layout.FarmTile` is (-6, 4) in Watney coordinates (data core (0, 0); (-6, -2) before 2026-12-16), 4 tiles square; its near edge is fixed at tx -2, so a larger farm grows toward smaller tx. Developer decision 2026-12-16: the farm may also grow down and left (toward larger ty), up to the same down-and-left distance as the buildings. The farm's depth now follows the building rows (spec US5, "Farm depth" below); what changes is listed there. Earlier note, still true for the pieces named: `Layout.FarmTile`/`Layout.FarmSize` (a larger square, or width and height), `FarmPoint` and the farm object's footprint and depth in `SceneBuilder.Farm.cs`, the no-overlap layout tests, and the farm golden image (a new candidate for the developer's approval; the approved image is not edited). The treemap itself already fits any rectangle. (screen x = (tx - ty) * 32, y = (tx + ty) * 16). It spans ty 4 to 8, clear of the house row and the buildings, and takes no bearing from the data core (which moves to the house row). The "not measured" note sits at the plot's far corner so it overlaps no file name.
- **Gone files**: a report file that no longer exists in the repo gets no plot; it is listed under `gone_files` in the snapshot.
- **Sol numbering**: starts at 1. Counter = highest `sol-NNNN.json` number in the main checkout's `snapshots` folder (FR-013). The number of the next day is one more than the highest in the main checkout's and the current worktree's copies (so a worktree never reuses a number it already wrote; see research R7).

## Farm depth (amendment 2026-12-16, US5, FR-018 to FR-021, research R14)

Developer request: "The farm should extend as far in the ty direction as the feature buildings." Mockup waived ("No need to approve images on that one. Just do it.").

- **Rule**: width 4 (tx -6 to -3) and top tile (-6, 4) are fixed. Rows = ceil(buildings / `BuildingsPerRow`). The last row's far edge is at ty `BuildingFirstY + BuildingPitch x (rows - 1) + BuildingSize` = 3 x rows + 7 with `BuildingFirstY` 8 (it was 6 until 2026-12-16; 004 T081 moves it; the code and the tests read the constant, never a literal 6 or 8). The farm's depth is that minus the top ty 4, but at least 4: `FarmDepth(n) = max(4, BuildingFirstY + BuildingPitch x (rows - 1) + BuildingSize - FarmTile.Y)` = `max(4, 3 x rows + 3)` at ty 8. So 0 buildings give 4, 1 to 4 give 6, 5 to 8 give 9, 9 to 12 give 12, 13 to 16 give 15, 17 to 20 give 18. Before the move (first row ty 6) the same rule gave 4, 4, 7, 10, 13. (Width and rows of four SUPERSEDED 2026-12-18, see the last section.)
- **Where it lives**: `Layout.FarmDepth(int buildingCount)` and `Layout.FarmWidth`; `SceneBuilder` passes its building count to `FarmDrawing`, `PresenceDrawing` and `Layout.FarmFigureTile(k, depth)`. No new project. The farm library does not know the buildings: it is given an area `(width, depth)` in tiles.
- **Clear of everything**: the farm stays at tx -6 to -3. The colony center (-2, 0) and the house row (ty 0) are above it (ty 4 and up), the offices (4, 2) and (8, 2) are at tx 0 and up (ty 2 to 3), the buildings at tx 3 and up (from ty 8), and the alien sites at tx 15 and up. Only larger ty is added, where nothing stands, so no overlap is possible; the T040 test pins it for 0 to 40 buildings.
- **Treemap**: `FarmDeriver` receives the area as width and depth (tiles); the squarified algorithm works in that rectangle, in tile units, so plots are about square on the ground. Still deterministic (sort by weight descending then path); area proportional to weight; same 1 percent grouping and 40-file limit, so a deeper farm only makes plots larger. The plots re-pack when the depth changes, which is once per four buildings.
- **Drawing**: the draw list stays in the unit square (u across, v along ty); `FarmDrawing.FarmPoint` maps u to `FarmWidth` tiles and v to the depth. Plot insets and the label height are in tile-relative terms so a plot does not look stretched: the draw list's constants are scaled by the area, not by the unit square. The farm object's footprint is rectangular, so the hover hit area, the painter's order and the no-overlap test use width and depth.
- **Wright's tiles**: `FarmFigureTile(k, depth)`: slot = k mod (4 x depth), tile = (-3 - slot mod 4, 4 + slot div 4). The first 16 slots equal today's, so figures do not jump when the farm grows.
- **Label, stale, empty**: the hover title stays above the top corner (004's rule: appears on hover only); the STALE mark and the "no data" text stay at the top of the farm; a stale farm shades its whole footprint; an empty one is one gray fallow slab (a single plot with the "no data" label) over the whole footprint.
- **Few and many features**: 0 buildings give exactly today's 4 by 4; 1 to 4 buildings now give 4 by 6 (after 004 T081), so every golden with a building also changes (T048); there is no cap (D1). If a real colony makes the map too tall, a cap is a one-line change in `FarmDepth`.
- **Golden images**: every fixture with at least one building changes once 004 T081 lands (the farm is 4 by 6 and the buildings move down 2 tiles); only the empty colony is unchanged. 004 T082 lists the candidates and the other specs re-render theirs; this feature's own candidates (T046, T048) are new files only; approved goldens are never edited.
- **Tests**: T038 to T045, Red-Green, in the Scene, Farm and Game test projects; no slow tests.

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

## Width and hover text (amendment 2026-12-18, FR-022 to FR-025)

Documents only for now; builds after 004 Phase 13.

- **Width**: `Layout.FarmWidth` and `FarmTile` become functions of N (004 FR-029): width = 4 + 3 x (N - 4), top tile (-2 - width, 4). The deriver already takes an area (width, depth). Nothing stands at negative tx from ty 4 on, so widening cannot overlap; a test pins it.
- **Text**: the plot names, "not measured" and "no data" marks leave the body. Each plot gets its own object id and its text goes through `Shapes.Label` into `Scene.Labels`, shown by `WithHover` (the path of every other hover label). A plot's text replaces the farm title while on a plot; the title (with stale or no data) shows where no plot is under the pointer (open).
- **Not measured**: a fallow texture (hatching) drawn on the plot, unlike crops, sparse crops, weeds and cracks, and unlike a plain slab.
