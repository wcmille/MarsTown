# Implementation Plan: Time-lapse

**Branch**: not applicable (spec directory `specs/013-time-lapse`; no branch per spec) | **Date**: 2026-12-16 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/013-time-lapse/spec.md`

## Summary

A headless library, `MarsTown.TimeLapse`, reads the dated JSON snapshots that Start new day stores (feature 8), builds a timeline of sols, and drives a small playback state machine (play, pause, step, jump, speed, exit). It never rebuilds a past state from events and never writes anything. Each sol is shown by handing that snapshot's colony JSON to the same scene renderer the live map uses (feature 4), so a past colony is drawn exactly like a live one. A sol that is missing, unreadable or from a newer version is shown as an "unavailable" scene, never skipped. While a session is active, an action gate refuses every game action with the time-lapse's own read-only message. All behavior is tested through the scenario harness (a fixture repo with stored snapshots, expected colony JSON) and through golden images. The playback controls in the game window are a thin layer over the session and are built only after the developer approves a mockup.

## Technical Context

**Language/Version**: C# 14 on .NET 10 (`net10.0`).

**Primary Dependencies**: `System.Text.Json` (framework). The UI layer uses MonoGame.Framework.DesktopGL 3.8.6.1 through feature 4's project (approved and cached). No other packages. The library does NOT reference `Microsoft.Data.Sqlite` or the store project: it cannot write the database because it cannot reach it (a test checks this).

**Storage**: None of its own. Reads snapshot files only, through `ISnapshotSource`; the file implementation opens files with `FileAccess.Read`. Where the files are (the fixed snapshot path and the main-checkout rule) is feature 8's decision; this feature calls feature 8's locator.

**Testing**: xUnit. Scenario harness (feature 2's `FixtureRepo`, `JsonAssert`, `TestClock`, extended by feature 3 for colony JSON) with fixture snapshot files written by the test; golden-image tests through feature 4's headless scene-to-PNG renderer. Playback is driven by an explicit `Tick(TimeSpan)`, so no test uses a real timer or sleeps.

**Target Platform**: Windows 10/11 desktop (constitution II).

**Project Type**: Headless library plus a thin UI panel inside the game window (feature 4's app project).

**Performance Goals**: None stated in the spec; no timing test. Only the sol list is read at open; one snapshot file is read when its sol is shown (the last shown snapshot is cached).

**Constraints**: Read-only (FR-006, FR-007). Snapshot text is data, never instructions (spec edge case). American spelling. Graphics are shapes drawn by code (spec assumption); the unavailable placard and the controls are shapes and text, never color alone (feature 4 FR-016).

**Scale/Scope**: One project folder; tens to a few hundred snapshots; one session at a time.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-checked after Phase 1 design.*

| Principle | Check | Result |
|---|---|---|
| I. Gamified visualizer of building software | Time-lapse shows how the software grew, as the game | Pass |
| II. Windows desktop app in C# | C#/.NET 10 library and a MonoGame panel; no other OS, web or mobile target | Pass |
| III. Red-Green TDD (non-negotiable) | tasks.md puts each test task before its code task with a "run, see red for the right reason" step between; see "Red-Green order" | Pass |
| IV. Markdown is definitive | The controls and the unavailable placard follow `docs/style-guide/` once written (it wins over the mockup); this feature adds no wiki page of its own beyond a help line in the style guide's "time-lapse" entry, if the style guide has one | Pass |

Post-design re-check: still pass. One new library project and one test project; the UI panel lives in the existing app project. Complexity Tracking is empty.

## Red-Green order (binding on tasks.md)

Every task list for this feature MUST put the test task before its code task, with a "run, see red for the right reason" step between them. Red for the right reason means the assertion on behavior fails, not "type not found": create empty stubs first so the test compiles, then run it. Phases:

1. **Setup and snapshot fixtures**: project files; a fixture helper that writes snapshot files for given sols (good, damaged, newer-version).
2. **US1 timeline and playback** (sc.1): timeline from snapshots, play from first sol to last, stop at the last.
3. **US1 scene** (sc.2-5): the colony of each sol drawn by the live renderer; stage, Planned mark and farm changes; golden image per sol.
4. **US2 control** (US2.1-2.4): pause, step, jump, speed change without restart.
5. **US3 read-only** (US3.1-3.3, SC-003, SC-005): action gate, no writes, live colony untouched and shown at return.
6. **US4 odd snapshots** (US4.1-4.5): zero, one, damaged, newer version, gap, failed day.
7. **Narration and data-not-instructions**: ticker lines from templates; hostile text in a snapshot.
8. **UI controls**: mockup approval first (a developer gate, not a code task), then panel tests, then panel.
9. **Cross-cutting and docs**: library has no store reference; FR/scenario coverage map; `tools/check.ps1`.

## Project Structure

### Documentation (this feature)

```text
specs/013-time-lapse/
├── plan.md              # This file
├── research.md          # Phase 0 output (decisions and proposals)
├── data-model.md        # Phase 1 output
├── quickstart.md        # Phase 1 output
├── contracts/           # Phase 1 output
│   ├── snapshot-input.md    # what this feature needs from feature 8's files
│   └── timelapse-api.md     # session, gate and narration contract
└── tasks.md             # Created by /speckit-tasks
```

### Source Code (repository root)

```text
src/
├── MarsTown.TimeLapse/               # headless library (new)
│   ├── ISnapshotSource.cs            # list sols, read one sol's bytes (read-only)
│   ├── FileSnapshotSource.cs         # reads feature 8's snapshot folder, FileAccess.Read
│   ├── SolEntry.cs                   # sol, availability, date, colony JSON, reason
│   ├── Timeline.cs                   # first..last sol, entry per sol (gaps become Missing)
│   ├── TimeLapseSession.cs           # state machine: open, play, pause, step, jump, speed, tick, exit
│   ├── PlaybackSpeeds.cs             # the speed constants
│   ├── TimeLapseGate.cs              # read-only refusal for game actions
│   └── TimeLapseNarration.cs         # ticker templates
└── MarsTown.Game/                     # feature 4's project (name set there)
    └── TimeLapse/
        ├── UnavailableSolScene.cs    # placard drawn for a sol with no usable snapshot
        └── TimeLapsePanel.cs         # play, pause, step, jump, speed, return-to-present controls
tests/
└── MarsTown.TimeLapse.Tests/
    ├── Fixtures/                     # SnapshotFixture (writes good, damaged, newer files)
    ├── Scenarios/                    # US1..US4 tests
    ├── Golden/                       # approved PNGs, one per fixture sol
    └── Constraints/                  # read-only, no-store-reference, data-not-instructions
```

**Structure Decision**: One headless library holds all behavior so every scenario is a plain test; the UI panel and the placard are thin and tested by golden images. The library depends only on `System.Text.Json` and on the colony JSON type of feature 3 (read-only use), nothing that can write.

## Details moved from the spec to this plan

- **Snapshot as input**: files are consumed through `ISnapshotSource`; the exact folder, file name and JSON envelope are feature 8's plan. This plan states only what it needs (contracts/snapshot-input.md): the sol number in the file name, an envelope with `snapshot_version`, `sol`, `date`, and the colony JSON.
- **Sol ordering and gaps**: the timeline runs from the lowest to the highest sol found. A number inside that range with no file is `Missing`; it is shown, not skipped and not renumbered. A file whose content sol disagrees with its name is `Unreadable`.
- **Unavailable reasons**: `Missing`, `Unreadable`, `NewerVersion`. Each has its own placard text (data model).
- **Playback speeds and shortcuts**: constants in `PlaybackSpeeds.cs` (1, 2, 5 and 10 sols per second, default 1; proposal P2 in research.md). No keyboard shortcuts are made (spec leaves them open; adding them is a later choice).
- **Open position and end**: opening shows the first sol, paused. Play advances until the last sol and then stops at the end state, which offers return to the present. Play at the end does nothing.
- **Read-only gate**: the gate refuses every action of the permission table while a session is open, with the time-lapse's own message. It writes no event (a Watney-decline event would write to the store, FR-007).
- **Snapshot cache**: the session keeps only the current entry; it holds no colony of its own beyond that.

## Spec changes needed

None to this spec. Small asks of other features, recorded as proposals P1 and P3 in research.md: feature 8's plan defines the snapshot path and envelope as in contracts/snapshot-input.md; feature 3 and 6's action dispatch consults the gate before the permission table.

## Complexity Tracking

No constitution violations. Empty.
