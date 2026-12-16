---

description: "Task list for Farm and Sols (feature 008)"
---

# Tasks: Farm and Sols

**Input**: Design documents from `specs/008-farm-and-sols/` (plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md)

**Tests**: REQUIRED (constitution III). Every code task is preceded by its test task and a "run, see red for the right reason" step. A test that is red only because a type or member is missing does not count: add a compiling stub that returns a wrong answer first. Run with `powershell -NoProfile -File tools/check.ps1 -Only MarsTown.Farm.Tests`. No fast test runs the real CodeMetrics or the real `dotnet test`.

**Prerequisites**: feature 002 built (`IClock`, `RepositoryLocator`, `ColonyStore.Report`, the harness). Tasks marked BLOCKED wait for feature 003 or 004.

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Setup

- [x] T001 Create `src/MarsTown.Farm/MarsTown.Farm.csproj` (net10.0, project reference to `MarsTown.Store`, no other packages) and `tests/MarsTown.Farm.Tests/MarsTown.Farm.Tests.csproj` (xUnit, references `MarsTown.Farm` and the harness types of `MarsTown.Store.Tests`); add both to `MarsTown.sln`.
- [x] T002 [P] Create `src/MarsTown.Farm/FarmSettings.cs` holding the plan constants (coverage thresholds 50 and 80, staleness 7 days, small-plot group 1 percent, CodeMetrics timeout 30 minutes, `SnapshotFolder` = `snapshots`, reserved agent name `MarsTown`); confirm `tools/check.ps1 -Only MarsTown.Farm.Tests` builds clean.

## Phase 2: Foundational (harness first)

- [x] T003 Write the failing smoke scenario in `tests/MarsTown.Farm.Tests/Scenarios/FarmHarnessSmokeTests.cs`: `FakeReportFolder` (writes a `summary.md` and `hotspots.md` from a list of files with cx, line coverage and not-measured rows) in `tests/MarsTown.Farm.Tests/Harness/`, plus `FakeCodeMetricsRunner`, `FakeFastTestRunner`, `FakePermissionGate`, `FakeColonySource`, `FakeGameEvents` implementing the ports of [contracts/ports.md](contracts/ports.md). Port interfaces are declared in `src/MarsTown.Farm/Ports.cs`, and `ReportReader` is a compiling stub that returns null; the smoke test reads a fake folder and asserts the run date.
- [x] T004 Run T003; confirm it fails on the assertion (the stub reader returns null), not for a missing type.
- [x] T005 Make the harness smoke test green with the smallest reader that reads the run date from `summary.md` (T008 completes the reader); the fakes stay in `tests/MarsTown.Farm.Tests/Harness/`.

## Phase 3: User Story 1 - The farm shows code health (P1)

**Goal**: a fixed report gives plots sized by complexity, states by coverage, and a draw list.

- [x] T006 [US1] Write failing report-reader tests in `tests/MarsTown.Farm.Tests/Scenarios/Us1ReportReaderTests.cs` against folders from `FakeReportFolder`: run date, commit and the STALE flag from `summary.md`; hotspot rows with `n/a` as no figure; the "Not measured" table; a missing folder gives null, never an exception; only Markdown is read (data-model.md `Report`, `ReportFile`).
- [x] T007 [US1] Run T006; confirm red (stub reader returns an empty report).
- [x] T008 [US1] Implement `src/MarsTown.Farm/Report/ReportReader.cs` (table splitter) and the `Report` and `ReportFile` types; T006 green.
- [x] T009 [US1] Write failing plot tests in `tests/MarsTown.Farm.Tests/Scenarios/Us1PlotTests.cs`: A (cx 40) and B (cx 10) get areas in ratio 4 to 1 (sc.1, SC-001); coverage 90, 30 and 65 give healthy, broken and struggling, with the 50 and 80 boundaries tested exactly (sc.2, FR-017, data-model.md `Plot.state`); no figure and a "Not measured" row give `not_measured`, never broken (sc.4, FR-005, FR-015); zero or missing cx gets weight 1 and the label `no complexity` (data-model.md `Plot.weight`, `Plot.label`); plots under 1 percent of total weight are grouped into one `N small files` plot with the worst member's state (data-model.md `Plot.members`); a file missing from the repo gets no plot and is listed in `gone_files`; a very large report still fits the area; the same report gives the same farm twice.
- [x] T010 [US1] Run T009; confirm red (stub deriver returns no plots).
- [x] T011 [US1] Implement `src/MarsTown.Farm/Plots/Treemap.cs` (squarified, deterministic order), `PlotState.cs`, `Plot.cs`, `FarmDeriver.cs`; T009 green.
- [x] T012 [US1] Write failing farm-state tests in `tests/MarsTown.Farm.Tests/Scenarios/Us1FarmStateTests.cs`: no report is `empty` with a "no data" label and no error (US3 sc.2, FR-009); a report older than 7 days is `stale` and keeps its plots (US3 sc.3); a report with the STALE flag is `stale` (data-model.md "Farm state").
- [x] T013 [US1] Run T012; confirm red, then implement the state rule in `FarmDeriver.cs`; T012 green.
- [x] T014 [US1] Write failing draw-list tests in `tests/MarsTown.Farm.Tests/Scenarios/Us1DrawListTests.cs`: healthy yields `crops` shapes, struggling `sparse_crops`, broken `weeds_cracks` (triangles and crack lines), not measured `fallow` with a "not measured" label; the shape sets differ so states differ without color (sc.3, FR-004); a grayscale reduction of the fill colors still leaves healthy and broken distinguishable by shape (SC-004); same farm gives the same list.
- [x] T015 [US1] Run T014; confirm red, then implement `src/MarsTown.Farm/Plots/FarmDrawList.cs`; T014 green.
- [ ] T016 [US1] (2026-12-16: built up to approval. 004's scene takes a `FarmLayer` (`SceneBuilder.Build(view, ticker, farm)`, `Layout.FarmTile`), `Plots/FarmLayers.cs` converts the draw list; the farm is at `Layout.FarmTile` (-6, 4) in Watney coordinates ((-6,-2) before them), up and left of the buildings (developer decision, replacing the first position (-2,3) in the old numbers); the render is the candidate `tests/MarsTown.Game.Tests/Golden/candidates/farm.png` with `FarmGoldenTests` skipped by name; owed: the developer's approval of the image.) Originally BLOCKED on feature 004 and on the developer's approval of a farm mockup (Hodor's rule): write the golden-image test for the farm in `tests/MarsTown.Farm.Tests/Scenarios/Us1GoldenImageTests.cs` through feature 4's headless renderer (FR-014 of 004), run it red with no stored image, have the developer approve the image, store it as golden, then green.

## Phase 4: User Story 2 - Start a new day (P1)

**Goal**: the commander's Start new day runs CodeMetrics, the fast tests, stores a snapshot and advances the sol.

- [x] T017 [US2] Write failing snapshot and counter tests in `tests/MarsTown.Farm.Tests/Scenarios/Us2SolTests.cs`: no snapshots gives counter 0 and the first day writes `snapshots/sol-0001.json` (sc.2); snapshots 1 to 3 give next 4; the file has the keys of [contracts/snapshot-v1.md](contracts/snapshot-v1.md) with the clock's date (sc.5); the same inputs give identical bytes; a write goes through a temp file so a failed write leaves no file (edge case); the main checkout's folder holding 1 to 5 and the worktree's 1 to 3 reads 5 (US4 sc.4, FR-013), and the next number is max of both plus one (research R7). Uses `FixtureRepo` with a real second worktree.
- [x] T018 [US2] Run T017; confirm red, then implement `src/MarsTown.Farm/Sols/MainCheckout.cs` (via `RepositoryLocator`), `SnapshotStore.cs`, `SolCounter.cs`; T017 green.
- [x] T019 [US2] Write failing new-day tests in `tests/MarsTown.Farm.Tests/Scenarios/Us2NewDayTests.cs` with all fakes: at sol 3 a commander's day runs the runner once, re-reads the report, writes sol 4 and the counter reads 4 (sc.1); the first day is sol 1 (sc.2); the fast tests run once after the report and results T1 red and T2 green are stored in the snapshot as of that day, as the authoritative run (sc.3, FR-016; data-model.md `Test result.name`, `Test result.outcome`, `Test result.status`; the precedence over agent reports is applied by features 7 and 9 reading `ITestResults`); a test runner that cannot run records `Test result.status` = `unreadable`, the day still advances to sol 4, and a message says the test run failed (sc.4); Watney and a named agent are refused by the gate, no runner starts, the counter is unchanged and no file is written (sc.6, SC-005; the refusal event is the gate's, not this feature's); a second `StartAsync` while the first is held open returns `AlreadyRunning`, starts nothing, and `IsRunning` is true while the first runs (edge cases); a snapshot write failure does not advance the day and gives a message; files in the report that are gone from the repo appear in `gone_files` of the snapshot; success and failure are recorded through `IGameEvents`; the order is runner, re-read, tests, snapshot, advance (FR-007).
- [x] T020 [US2] Run T019; confirm red, then implement `src/MarsTown.Farm/Days/NewDay.cs` (gate, `Interlocked` guard, order of steps, outcomes) and `NewDayOutcome.cs`; T019 green.
- [x] T021 [P] [US2] Write failing tests for `ITestResults.Latest` in `tests/MarsTown.Farm.Tests/Scenarios/Us2TestResultsTests.cs` (latest snapshot's results; none gives null; `Test result.status` `unreadable` is reported as unreadable, never as passing; data-model.md `Test result.status`), run red, then implement `src/MarsTown.Farm/Sols/TestResultsReader.cs`; green. Feature 7 and 9 use this.

## Phase 5: User Story 3 - A failed run leaves a stale farm (P1)

**Goal**: a failed CodeMetrics run changes nothing but the stale mark.

- [x] T022 [US3] Write failing scenarios in `tests/MarsTown.Farm.Tests/Scenarios/Us3FailedRunTests.cs`: at sol 3 a failing runner keeps the old report, the farm is `stale`, the counter reads 3, no snapshot is written, no test run starts, and a message says the run failed (sc.1, FR-008, SC-002; the "tests are not run when CodeMetrics fails" reading is research R9's order); the failure is recorded as `new_day_failed`; after a failed day a later successful day clears the stale mark and advances by one (sc.4); a runner that throws or times out counts as a failure; in every scripted case a farm (stale or empty) is returned and no error (SC-003).
- [x] T023 [US3] Run T022; confirm red, then implement the failure path and the stale rule from `IGameEvents.LatestNewDay` in `NewDay.cs` and `FarmDeriver.cs`; T022 green.

## Phase 6: User Story 4 - Snapshots build a history (P2)

- [x] T024 [US4] Write failing scenarios in `tests/MarsTown.Farm.Tests/Scenarios/Us4HistoryTests.cs`: three successful days give three snapshots in sol order, each with its date (sc.1); a failed day between two good ones leaves no snapshot and the numbers stay consecutive (sc.2); after a snapshot the file sits at the fixed path, `git status` shows it untracked and `git log` shows no new commit, merge or push (sc.3, FR-012); a source scan test asserts `src/MarsTown.Farm` contains no call to `git commit`, `merge` or `push`.
- [x] T025 [US4] Run T024; confirm red (or, if it passes at once, strengthen the test until it can fail), then adjust `SnapshotStore.cs`; green.

## Phase 7: Real tools and the store

- [x] T026 [P] Write failing parser tests in `tests/MarsTown.Farm.Tests/Scenarios/TrxParserTests.cs` with a small TRX sample string: `Passed` gives green, `Failed` gives red, other outcomes ignored, empty or invalid XML gives unreadable (research R4); run red; implement `src/MarsTown.Farm/Runners/TrxParser.cs`; green.
- [x] T027 Implement `src/MarsTown.Farm/Runners/CodeMetricsRunner.cs` and `FastTestRunner.cs` (the plan's command lines, resolved from the main checkout, timeout, exit code mapping) with `Category=Slow` tests in `tests/MarsTown.Farm.Tests/Slow/RealToolTests.cs` written first and seen red (stub returns Ok without running); they run a tiny fixture project once and are not part of the fast suite. List them as owed in the report.
- [x] T028 Write a failing scenario in `tests/MarsTown.Farm.Tests/Scenarios/GameEventsTests.cs` against a real `FixtureRepo` store: a day's outcome is stored as a template v2 report (v2 because actor `commander` with agent `MarsTown` is a v2 rule; the plan said v1) (actor `commander`, agent `MarsTown`, `place_type` `farm`, `detail.event`), `LatestNewDay` returns it, and the store rejects nothing; run red; implement `src/MarsTown.Farm/Days/StoreGameEvents.cs` over `ColonyStore`; green.

## Phase 8: Feature 003 and 004 hooks (BLOCKED until those features are built)

- [x] T029 BLOCKED on 003: write a failing test that `start-new-day` is commander-only through feature 3's real permission table and that a refusal is recorded once; run red; implement the `IPermissionGate` adapter in `src/MarsTown.Farm/Adapters/PermissionGateAdapter.cs`; green.
- [x] T030 BLOCKED on 003: write a failing test that the snapshot's `colony` equals feature 3's derived colony JSON for a fixture and that agent `MarsTown` raises no unknown-agent warning (research R5, P2); run red; implement `Adapters/ColonySourceAdapter.cs`; green.
- [ ] T031 (2026-12-16: the live map shows the farm, its stale and empty labels and the new-day messages in the ticker (`FolderSource`, `MapSession`, `FolderFarmTests`). Owed: a Start new day button and a run-in-progress indicator on the desk, which need an approved mockup; the approved desk board has neither.) Originally BLOCKED on 004 and 006: expose `NewDay.StartAsync`, `IsRunning` and the farm state to the UI (a run-in-progress indicator, the stale and empty labels, the messages); tests are 004's and 006's scenarios; list the hand-off in the report.

## Phase 9: Polish

- [x] T032 [P] Run `tools/check.ps1 -Only MarsTown.Farm.Tests`, `dotnet format --verify-no-changes`, and `py tools/complexity.py src/MarsTown.Farm`; fix findings test-first.
- [x] T033 [P] Run `powershell -NoProfile -File tools/tdd_check.ps1` before reporting; list owed slow tests (T027) and blocked tasks (T016, T029 to T031).

## Dependencies

Phase 1, then 2, then US1 (T006 to T015) and the sol tasks T017 to T018 can run in parallel; T019 needs T008, T011 and T018; US3 needs T020; US4 needs T018 and T020; Phase 7 needs T020; Phase 8 needs features 003, 004, 006.

## Implementation strategy

MVP is US1 plus US2 with fakes (T001 to T021). Then US3, US4, the real tools and the store events, and last the blocked adapters.

## Phase 10: Steps that later features join (optional; BLOCKED until 002 template v2 and 009 exist)

Added by the 2026-12-16 reconciliation ([contracts/ports.md](contracts/ports.md) "Steps that later features join"). `NewDay` builds and ships without them; T034 and T036 are independent of each other.

- [x] T034 Write failing scenarios in `tests/MarsTown.Farm.Tests/Scenarios/TestResultEventTests.cs` with fakes (`FakeGameEvents`, `FakeTrackedTests`): after the fast tests run and before the snapshot is written, `NewDay` records one `test_result` event (`source` `game`, `outcome` `ok` or `unreadable`, `sol`, and the red and green results only of tests in the tracked list; `results` is `[]` when unreadable; data-model.md `Test result.status`); actor `commander`, agent `MarsTown`; with no tracked-tests source or no template v2 the step is skipped and the day is unchanged; a failed CodeMetrics run records no `test_result`; the order is tests, event, snapshot. Run red against a compiling stub that records nothing.
- [x] T035 Implement the step in `src/MarsTown.Farm/Days/NewDay.cs` and `StoreGameEvents.cs` (a `ITrackedTests` port supplying feature 009's `AlienColony.TrackedTests`); T034 green; add one scenario against a real `FixtureRepo` store once 002's template v2 block exists.
- [x] T036 Write failing scenarios in `tests/MarsTown.Farm.Tests/Scenarios/LostAlienCloserTests.cs` with a `FakeLostAlienCloser`: after the `test_result` event `NewDay` calls `ILostAlienCloser.Close(store)` once per successful day and not on a failed day or a refusal; a throwing closer does not stop the day or the snapshot (the failure is a message). Run red against a stub that never calls it.
- [x] T037 (2026-12-16: the call is built with T036; the adapters `LostAlienCloserAdapter` and `TrackedTestsAdapter` built by 009 T020-T021, tested in `AlienAdaptersTests`.) Implement the call in `src/MarsTown.Farm/Days/NewDay.cs` and the adapter to feature 009's `LostAlienCloser` in `src/MarsTown.Farm/Adapters/LostAlienCloserAdapter.cs`; T036 green (adapter BLOCKED on 009).

## Phase 11: User Story 5 - The farm is as deep as the buildings (P2)

Added 2026-12-16 from the developer's request (spec.md US5, FR-018 to FR-021, SC-006; plan.md "Farm depth"; research R14). The developer waived the mockup ("No need to approve images on that one. Just do it."), so no drawing task here waits for a board. Golden images still follow the golden policy: any changed render is a new candidate in `tests/MarsTown.Game.Tests/Golden/candidates/`, approved individually later; an approved golden is never edited. Tests are in `tests/MarsTown.Scene.Tests` (layout, scene) and `tests/MarsTown.Farm.Tests` (treemap).

- [ ] T038 [US5] Write failing layout tests in `tests/MarsTown.Scene.Tests/LayoutTests.cs` against a compiling stub `Layout.FarmDepth(int buildingCount)` that returns `FarmSize`: the depth is 4, 4, 7 and 10 for 1, 4, 5 and 9 buildings (sc.1, FR-018); 0 buildings gives 4; 8 gives 7, 12 gives 10, 13 gives 13 and 17 gives 16 (SC-006); the depth equals the far edge of the last building row minus the farm's top ty (`BuildingTile(count - 1).Y + 2 - FarmTile.Y`, rounded up to the row end, sc.2); the depth is never under `FarmSize`, even if the building constants change (the 4 by 4 minimum, checked with a property over 0 to 60 buildings); the width and `FarmTile` are unchanged. Run red against the stub (the depth is 4 for every count).
- [ ] T039 [US5] Implement `Layout.FarmDepth`, `Layout.FarmWidth` (= 4; `FarmSize` stays as the minimum depth, renamed `FarmMinDepth` with `FarmSize` kept only if other code needs it) and `Layout.FarmFootprint(buildingCount)`; T038 green.
- [ ] T040 [US5] Write failing no-overlap tests in `tests/MarsTown.Scene.Tests/LayoutTests.cs` (extend the existing footprint test at line 33 and 107): for 0 to 40 buildings the farm footprint (4 wide, `FarmDepth` deep) shares no tile with any building, house (to 12 houses), the data core, the colony center (-2, 0), the offices (0, 2) and (4, 2), or an alien site (6 sites), and the farm's near edge ty equals the last building row's far edge for 5 and 9 buildings (sc.3, FR-019). Run red against the T038 stub (the footprint stays 4 by 4, so the equality fails), then green with T039.
- [ ] T041 [US5] Write failing treemap tests in `tests/MarsTown.Farm.Tests/Scenarios/Us5TreemapTests.cs`: the same 12 weighted files laid out in areas 4 x 4, 4 x 7 and 4 x 13 (as unit-square aspect 1, 1.75 and 3.25) keep each plot's area proportional to its weight within 1 percent (FR-020, FR-002); every plot lies inside the area and none overlap; the mean plot aspect ratio on the ground stays under 3 in every case (near-square plots); the same input gives the same list twice; the 1 percent grouping and the 40-file cap are the same at every depth. Run red against a stub deriver that ignores the aspect (it lays out in the unit square, so the 4 x 13 areas are wrong).
- [ ] T042 [US5] Make `Treemap` and `FarmDeriver` take the area's width and height (tiles) instead of assuming a square, and `FarmArea` carry them; T041 green. `FarmDrawList` constants that assume a square (the label height, the 4 px inset, the "not measured" corner note) use the area's size.
- [ ] T043 [US5] [P] Write failing figure-tile tests in `tests/MarsTown.Scene.Tests/LayoutTests.cs` and `Scenarios/WorkplaceFigureTests.cs` against a stub `Layout.FarmFigureTile(int k, int depth)` that ignores the depth: with depth 4 the tile for k 0 to 40 equals today's (the existing 4 by 4 expectations pass unchanged, sc.5); with depth 7 and 13 the first 16 tiles equal the depth-4 tiles, then the order continues with ty ascending and tx descending to tile 4 x depth, and wraps after it (FR-021); every tile lies inside the farm footprint; the scene draws the farm's marks identically with and without Wrights at depth 7 (014 R13's pin, extended). Run red against the stub, then implement `FarmFigureTile(k, depth)` and make `PresenceDrawing` pass `FarmDepth(buildingCount)`; green.
- [ ] T044 [US5] Write failing scene tests in `tests/MarsTown.Scene.Tests/Scenarios/FarmLayerTests.cs`: with 5 and 9 buildings the farm map object's footprint is 4 by 7 and 4 by 10 tiles (the hit area for hover covers all of it), its marks fill the footprint (the farm pane corners project to the footprint corners, `FarmPoint` maps unit u to 4 tiles and unit v to the depth), the hover label stays at the top corner of the farm (D5, unchanged from 004's rule), the STALE and no-data marks stay at the top, a stale farm shades the whole footprint, and an empty farm draws one gray fallow slab over the whole footprint labeled "no data" (sc.6). Run red against the stub footprint (4 by 4), then implement in `FarmDrawing.cs` (`FarmPoint` takes the width and depth, `MapObject` takes a rectangular footprint) and `SceneBuilder.cs`, which passes the building count; green. Painter order (depth sort) puts the taller farm behind the buildings it stands beside: pin it with a scene test.
- [ ] T045 [US5] Write a failing end-to-end scenario in `tests/MarsTown.Game.Tests/FolderFarmTests.cs`: a repository with 5 specs and a fake report shows a farm 7 tiles deep whose plots lie in the 4 by 7 area, and the same repository with 4 specs shows the 4 by 4 farm; run red, then green with T042 to T044.
- [ ] T046 [US5] Render the changed images as new candidates only (never edit an approved golden): a colony with 5 buildings (the farm 4 by 7), one with 9 (4 by 10), the farm with 5 Wrights on the taller farm, and the empty and stale taller farm, written to `tests/MarsTown.Game.Tests/Golden/candidates/` with their tests skipped by name until the developer approves each, one by one. Candidates that already exist and are affected: see the list in the report of this amendment (stages, sample-sheet, and any golden whose fixture has more than four buildings, found by running the golden tests and diffing; `three-specs`, `height`, `progress`, `tentative`, `cutaway`, `stale`, `presence`, `empty` and the alien and workplace images have four or fewer and are unchanged).
- [ ] T047 [P] [US5] Update `docs/style-guide/farm.md` and `docs/style-guide/map.md` "Growth directions" to say the farm is built (not "nothing is enlarged yet"), regenerate the HTML mirror with `dotnet run --project src/MarsTown.Docs.Cli -- generate`, run `tools/check.ps1`, `dotnet format --verify-no-changes` and `py tools/complexity.py src/MarsTown.Farm src/MarsTown.Scene`, and `tools/tdd_check.ps1`.

Dependencies for Phase 11: T038 to T040 first (the depth rule), then T041 to T042 (treemap) and T043 (figures) in parallel, then T044 to T045 (scene and end to end), then T046 and T047.
