# Implementation Plan: Floyd and Aliens

**Branch**: not applicable (spec directory `specs/009-floyd-and-aliens`; no branch per spec) | **Date**: 2026-12-16 (re-scoped) | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/009-floyd-and-aliens/spec.md`

## Summary

Aliens are not stored as their own rows. Floyd's reports, the game's and agents' test results and the lost-alien closes are events in the colony store (002, template v2, already built). The alien picture is a pure projection over those events in a new headless library `MarsTown.Aliens`: each alien gets an id, state (open, wounded, dead, closed as lost), source, worktree, branch and history, and Floyd gets a hunt state. A second step turns the aliens into a layout of at most 12 shapes and an exact count label. A contributor adds the result to the colony JSON (003's hook, as Carol's does), `MarsTown.Scene` reads it and draws the alien site as a new part of the scene (as 012 added stakes and flags), and Floyd is drawn at the site from 005's presence row. Feature 8 already calls a closer and records the game's test run through ports; this plan supplies the closer and the adapters, and changes the run's record so red tests that have no alien yet are stored. The game never runs Floyd, fixes bugs, commits, merges or pushes. Everything is built Red-Green, the projection tested in memory (fast) and a few scenarios through the real store.

## Amendment 2026-12-16: one attack site per Floyd

Several Floyds work like several Hodors (developer decision): one shared house, one name, told apart by worktree path. Each gets his own site; site k at tile (15, 8 + 5k) in Watney coordinates (the first row is level with the first building row; 8 since 2026-12-16, was 6), down and left of the first, ordered by path as 005 orders rows, at most 6 drawn, each with its own 12-shape cap and count label, Floyd drawn at his own site by matching his presence row's worktree. Reasoning and alternatives: [research.md](research.md) R17. Built parts that change: the projector (hunt state per worktree path, `Sites`), `AlienColony.Floyd`, `AlienSiteLayout.Build`, the contributor's JSON, the scene reader and `ColonyView.Alien`, and the tests listed on tasks T041 to T049. Unchanged: the store and templates (002), 003's registry and place type, 004's ticker, 005, the closer, the 008 adapters. Tasks: Phase 9 (data side) and Phase 10 (drawing), in [tasks.md](tasks.md). (Amended 2026-12-18: tx is 3N + 3, 004 FR-030; 15 with 4 buildings per line. Built under 004.)


## Amendment 2026-12-16: a dead alien's body leaves when its fix is on main

Developer decision (clarified to "only the aliens associated with check-ins to main"). Per alien, not per site: a dead alien is hidden once the `commit` on its own green `test_result` is an ancestor of main. New: the optional `detail.results[].commit` on green (002's template v2, T059-T060; Floyd's line in `docs/Agent_Project.md`, T069), `Alien.FixCommit`, the port `IMainHistory` with a fake in tests and a real `GitMainHistory` (slow test), `Project(rows, landed)` and the filter in `AlienSites.List`. Reasoning and rejected alternatives: [research.md](research.md) R18. Unchanged: the scene, the drawing, the count label, every golden image (none draws a hidden body). No mockup. Tasks: Phase 11 in [tasks.md](tasks.md). Red-Green order: T059 before T060; T061 before T062; T063 before T064; T065 before T066; T067 after T060; T068 after T066.

## What changed in the re-scope

The first plan had a store phase (template v2, triggers, views, documentation), a private store gate, an Alien layout drawn "in feature 4's UI project", a call into 008 owed "once 008 exists" and a closer taking the store as an argument. Now: the store work is built and accepted (002); the drawing goes into `MarsTown.Scene` and the render and golden checks into `MarsTown.Game.Tests` (012's path); 008 exists and its ports take no store argument, so the closer takes the store in its constructor. The audit is [research.md](research.md) R0.

## Technical Context

**Language/Version**: C# 14 on .NET 10 (net10.0).

**Primary Dependencies**: `MarsTown.Store` (`ColonyStore.History`, `HistoryFilter`, `IClock`; `Microsoft.Data.Sqlite` comes with it), `MarsTown.Colony` (`IColonyContributor`, `ColonyExtensions`), `System.Text.Json` (framework). No new packages and no download. `MarsTown.Scene` has no MonoGame reference and keeps none; MonoGame 3.8.6.1 stays in `MarsTown.Game` (approved and cached).

**Storage**: none of its own. Events in 002's SQLite database; no store schema change.

**Testing**: xUnit. Projection and layout tests build event rows in memory. Scenario tests use the 002 harness files (linked) and the real store. Scene tests assert primitives by part name (`tests/MarsTown.Scene.Tests`). Golden candidates render through 004's `SceneImage` in `tests/MarsTown.Game.Tests`.

**Target Platform**: Windows 10/11 desktop (constitution II).

**Project Type**: one new headless library plus its tests, an extension of `MarsTown.Scene` and `MarsTown.Game`, and three small edits in `MarsTown.Farm` and `MarsTown.Game`.

**Performance Goals**: none stated; the projection reads the history and folds it, tens of thousands of events; no timing test.

**Constraints**: Never runs Floyd or fixes bugs; never commits, merges or pushes (FR-013). Stored text is data only. Missing or unreadable test results show aliens stale, never dead (FR-014). Shapes drawn by code, no asset files; state never told by color alone (004 FR-016, `NotByColorAloneTests`). American spelling.

**Scale/Scope**: One repository; hundreds of aliens at most; 12 shapes drawn.

## Constitution Check

| Principle | Check | Result |
|---|---|---|
| I. Gamified visualizer of building software | Shows the open bugs of the build as aliens | Pass |
| II. Windows desktop app in C# | C# library, windows-only game | Pass |
| III. Red-Green TDD (non-negotiable) | Every phase in tasks.md is: failing test, run and see red for the right reason, then code; a test that passes at once is a characterization test and is broken once on purpose | Pass |
| IV. Markdown is definitive | `docs/style-guide/aliens.md` (a stub) is filled when the drawing is approved; `docs/Agent_Project.md` gets a short Floyd reporting note | Pass |

Post-design re-check: pass. One new library and one new test project; no store change. Complexity Tracking is empty.

## Red-Green order (binding on tasks.md)

1. **Setup**: the two projects, built clean.
2. **US1** projection of Floyd's reports and hunt (sc.1-3), then the layout (sc.4-5, the shape cap), then the contributor and the colony JSON section.
3. **US2** red and green moves, return home, a dead alien that fails again.
4. **US3** failing tests as aliens, one alien per test, currency, stale, closed as lost (the closer), persistence over sessions; then the 008 hand-offs (record every red test; the adapters, 008 T037).
5. **US4** the event history through the real store.
6. **Scene and drawing** (stops at the mockup gate): the colony reader and the site, Floyd at the site, the ticker verbs, golden candidates, the grayscale check.
7. **Polish**: game registration, docs, complexity, quickstart.

Phases 2 to 5 and the colony JSON need no mockup. Only the drawing stops at the gate.

## Project Structure

### Documentation (this feature)

```text
specs/009-floyd-and-aliens/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── report-template-v2.md      # pointer to 002's v2; what 009 reads
│   ├── aliens-library.md
│   └── aliens-colony-json.md
├── checklists/requirements.md
└── tasks.md
```

### Source Code (repository root)

```text
src/
├── MarsTown.Aliens/                # new, headless (refs Store, Colony)
│   ├── EventRow.cs                 # one stored event, parsed
│   ├── StoreEventReader.cs         # history query -> EventRow list
│   ├── Alien.cs                    # Alien, AlienState, AlienSource, AlienEvent
│   ├── FloydState.cs               # Home, Hunting, AtSite
│   ├── AlienProjector.cs           # fold: events -> AlienColony
│   ├── AlienColony.cs              # aliens, Floyd's state, stale flags, tracked tests
│   ├── AlienSiteLayout.cs          # at most 12 shapes, count label
│   ├── AlienContributor.cs         # the `aliens` colony JSON section and `alien` objects
│   └── LostAlienCloser.cs          # appends alien_closed events
├── MarsTown.Farm/Adapters/         # 008 T037: LostAlienCloserAdapter, TrackedTestsAdapter (edit of 008, smallest)
├── MarsTown.Farm/Days/NewDay.cs    # edit: record every red result (research R13)
├── MarsTown.Scene/                 # extended
│   ├── ColonyView.cs, ColonyReader.cs      # read the `aliens` section (AlienSiteView)
│   ├── SceneBuilder.Aliens.cs              # the site, the shapes, the label, Floyd's spot
│   ├── Layout.cs                           # AlienSiteTile(index): (15, 5 x index) (developer's choice, D2)
│   ├── SceneBuilder.Presence.cs            # a standing or walking figure may use its Floyd's site (by worktree path)
│   ├── Presence/PresenceView.cs            # reads worktree_path and branch of a presence row (amended)
│   └── Ticker.cs                           # verbs for test_result and alien_closed
└── MarsTown.Game/FolderSource.cs   # register AlienContributor beside PresenceContributor
tests/
├── MarsTown.Aliens.Tests/          # new
│   ├── ProjectorTests.cs           # in memory, US1-US4
│   ├── LayoutTests.cs
│   ├── ContributorTests.cs
│   ├── Scenarios/                  # real store (harness files linked from Store.Tests)
│   └── (no Golden folder: goldens live with the other goldens)
├── MarsTown.Scene.Tests/Scenarios/AlienSiteTests.cs
├── MarsTown.Farm.Tests/Scenarios/    # edits for the red-results record and the adapters
└── MarsTown.Game.Tests/AlienGoldenTests.cs, Golden/candidates/alien-*.png
```

**Structure Decision**: Aliens are a derived view, so no table is added. A separate library keeps the feature headless and keeps 002's store free of game rules. Drawing is a part of the one scene (012's choice), not a second path. The contributor makes the colony JSON the single source the scene reads.

## Assumptions (decided in planning)

- **A1**: Floyd is the agent named `Floyd`. A hunt starts with his `started` report and ends with his `done`. His `bug_found` report (template v2) carries N and one entry per bug.
- **A2**: How the game learns of test results: agents report `test_result` events; the game's own run (008) records the same kind with `source: game`. The latest event for a test wins, so a game run, which is later than the reports before it, wins on disagreement (FR-015). The game's run records every red result and the green results of tracked tests (R13).
- **A3**: Alien identity: an alien from a Floyd report is `<event id>-<index>`; an alien from a failing test with no alien yet is `<event id>-t<index>`. Aliens are keyed by worktree path and branch.
- **A4**: A green result with no `commit` on an open alien (no red yet) changes nothing. A green with a `commit` kills it: the fix is named, so a red that was never reported must not leave a fixed bug alive (amended 2026-12-20). The same holds for a green with a `commit` stored before the `bug_found` that names its test (same worktree and branch), if no alien existed for the green to act on.
- **A5**: Which tests count for aliens: the fast tests the game's run covers (008 runs `Category!=Slow`). Agents may report any test.
- **A6**: A bug with no test yet is tied to a later test by the bug's id: a red `test_result` entry that names `bug` adopts that id's open alien and gives it the test name.
- **A7**: "Lost": at Start new day, after the game's results are recorded, each open alien that came from a Floyd report, has no test and was reported before that moment, is closed as lost (research R6 for the stricter reading).
- **A8**: A site is drawn only while it is listed: an alien exists (see the retire rule) or its Floyd is out (R15, amended: per worktree path).
- **A10**: One Floyd is one worktree path; sites are ordered by worktree path and stand at (15, 5k); at most 6 (R17).
- **A9**: Test names are the full names the TRX gives (`Namespace.Class.Method`); Floyd reports the same (R5, R12).

## Decisions needed from the developer

Listed with a recommendation each in [research.md](research.md) and in the report of this re-scope:

- **D1 Mockup**: approve a detail board of the alien site (all states, the cap, stale, Floyd at the site, a grayscale strip). Gates every drawing task.
- **D2 Tile**: where the alien site stands (down and right per the style guide; the concept board draws it nearer the center).
- **D3 Golden images**: each candidate approved individually; none exists until D1.
- **D4 Label**: the spec's label is the exact open plus wounded count; the concept board reads "3 bugs found, 1 wounded". Keep the spec's.
- **D5 008 edit**: record every red test (R13).
- **D6 Lost rule**: the spec's wording or the stricter reading (R6).
- **D7 Floyd's instructions**: Floyd's definition file must tell him to report (R12); not edited here.
- **D9 One Floyd = one worktree path** (R17), sites in worktree path order at tiles (15, 8 + 5k) (first ty is `Layout.AlienSiteFirstY` = `BuildingFirstY`; 6 before 2026-12-16). (tx amended 2026-12-18: 3N + 3, 004 FR-030.)
- **D10 Site cap**: 6 sites, the sixth with a "+N more sites" label.
- **D11 Retire rule** (amended 2026-12-22, developer: "an alien site that had aliens and now has none disappears"): a site with no open or wounded alien and Floyd not out (not hunting, not at the site) is retired at once, with no wait for a Start new day or a game test run. Dead and closed aliens stay in `AlienColony.Aliens` and in the history; they no longer keep a site listed. This replaces the earlier rule "goes away after the next Start new day"; `lastGameRun` is gone from the projector.
- **D12 Order**: worktree path (as 005) or first appearance (R17 alternative b).
- **D8 Adapters**: in `MarsTown.Farm` (008 T037) or in `MarsTown.Game` (R7).
- **D13 Fix commit field**: the optional `commit` on a green result (R18), reported by Floyd after he commits the fix; the alternative is a branch-merged rule, which hides every dead alien of a merged branch and every body of a fresh branch at once (rejected).
- **D14 Game run commit**: whether the game's own green results also carry `commit` (HEAD of a clean folder), so aliens killed by the game alone have their bodies hidden too (008 edit, T067); without it the body stays in the data, but a site with no open or wounded alien is retired at once anyway (D11).
- **D15 Squash merges**: a squash or rebase merge leaves the body in the data (it keeps no site listed once nothing is open or wounded, D11); patch-id matching is left out.
- No download, no new package, no new technology.

## Complexity Tracking

Empty.
