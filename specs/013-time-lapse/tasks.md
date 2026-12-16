---

description: "Task list for Time-lapse (feature 013)"
---

# Tasks: Time-lapse

**Input**: Design documents from `specs/013-time-lapse/` (plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md)

**Tests**: REQUIRED (constitution III). Every code task is preceded by its test task and a "run, see red for the right reason" step. Red for the right reason means a behavior assertion fails; create empty stubs first so the test compiles. Run with `pwsh tools/check.ps1 -Only MarsTown.TimeLapse.Tests`.

**Prerequisites**: features 2, 3, 4, 8 and 12 are built (harness, colony JSON, scene-to-PNG renderer, snapshot writer, building visuals). Names of their types are set by their plans; adapt call sites if they differ and say so in the report.

**Organization**: Grouped by user story in the plan's Red-Green order.

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Setup

- [ ] T001 Create `src/MarsTown.TimeLapse` (library, net10.0, no package other than the framework; references feature 3's colony JSON project only) and `tests/MarsTown.TimeLapse.Tests` (xUnit, references the library, feature 2's harness and feature 4's renderer); add both to `MarsTown.sln`.
- [ ] T002 [P] Confirm `pwsh tools/check.ps1 -Only MarsTown.TimeLapse.Tests` builds clean (warnings as errors, format check) on the empty projects.

## Phase 2: Foundational (fixtures first)

- [ ] T003 Write the failing test for `SnapshotFixture` in `tests/MarsTown.TimeLapse.Tests/Fixtures/SnapshotFixtureTests.cs`: it writes snapshot files for given sols in a temp fixture repo using the envelope of contracts/snapshot-input.md (good, damaged, newer-version, gap) and `FileSnapshotSource.ListSols()` returns the sols ascending, ignoring files with no sol number; `Read(sol)` returns the bytes (contracts/snapshot-input.md).
- [ ] T004 Run T003 against empty stubs of `ISnapshotSource`, `FileSnapshotSource` and `SnapshotFixture`; confirm red because the listing is empty or wrong.
- [ ] T005 Implement `src/MarsTown.TimeLapse/ISnapshotSource.cs`, `FileSnapshotSource.cs` (folder from feature 8's locator, `FileAccess.Read`, `FileShare.Read`; research R3, P5) and `tests/.../Fixtures/SnapshotFixture.cs`; T003 green.

## Phase 3: User Story 1 - Watch the colony grow (P1)

**Goal**: play from the first sol to the last, each sol drawn as stored, then stop.

**Independent test**: a fixture with sols 1 to 3; the colony shown at each sol equals the expected JSON and its golden image.

- [ ] T006 [US1] Write failing tests US1 sc.1 in `tests/.../Scenarios/Us1PlaybackTests.cs`: `Timeline.Load` over sols 1, 2, 3 gives `FirstSol` 1, `LastSol` 3 and `Entry(n).Colony` equal to the stored colony JSON; open shows sol 1 paused; play then `Tick` by one second per sol shows sol 1, 2, 3 in order and the mode becomes `AtEnd` at sol 3; play at `AtEnd` changes nothing; the same test runs on a second fixture project folder with different specs and no MarsTown paths (FR-014); the colony and date of an entry exist only when it is available (data-model.md `Timeline`, `TimeLapseSession.Mode`, `TimeLapseSession.CurrentSol`, `SolEntry.Colony`, `SolEntry.Date`; research R2, P6).
- [ ] T007 [US1] Run T006 against stubs; confirm red (wrong sols or mode).
- [ ] T008 [US1] Implement `SolEntry.cs` (Available only for now), `Timeline.cs`, `TimeLapseSession.cs` (`Open`, `Play`, `Tick`, the `Mode` transitions) and the `TimeLapseView` result, `PlaybackSpeeds.cs` (default 1 sol per second; proposal P2) in `src/MarsTown.TimeLapse/`; T006 green.
- [ ] T009 [US1] Write failing scene tests US1 sc.2 to sc.4 in `tests/.../Scenarios/Us1SceneTests.cs`: a building with 2 of 5 tasks at sol 2 and 5 of 5 at sol 3 grows from 2 solid floors with wireframe to 5 floors with none; a spec Draft at sol 2 and Planned at sol 3 shows the Planned mark at sol 3 only; a farm plot whose coverage falls shows the broken picture (weeds, cracked glass) by shape, with the stored colony fed to feature 4's scene renderer and the scene description (building floors, mark, plot state) asserted through the renderer's scene model, not pixels; a building with 40 tasks at a sol is 30 floors high with the true count 40 in its label (FR-004, FR-005, FR-016 via feature 12).
- [ ] T010 [US1] Run T009; confirm red because the session's scene input is not wired to the renderer.
- [ ] T011 [US1] Add `TimeLapseSession`'s scene input (the available entry's `Colony` handed unchanged to the renderer; the last entry cached) in `src/MarsTown.TimeLapse/TimeLapseSession.cs`; T009 green.
- [ ] T012 [US1] Write failing golden-image tests US1 sc.5 in `tests/.../Scenarios/Us1GoldenTests.cs`: render the scene at each fixture sol to PNG and compare with `tests/.../Golden/sol-N.png` (FR-013, SC-002). Run red (no golden yet, missing file), then render each image, have the developer approve it (a developer gate: do not store an unapproved image), store it, and re-run green. Also assert two renders of the same sol are identical.
- [ ] T013 [US1] Write failing tests that the ticker narration names the sol: `TimeLapseNarration.Line` gives "Time-lapse: showing sol 2 of 3 (2026-12-17)." for the fixture in `tests/.../Scenarios/Us1NarrationTests.cs` (FR-012, research R6); run red, then implement `TimeLapseNarration.cs` and the date parse and reformat; green.

## Phase 4: User Story 2 - Step and jump to a sol (P2)

**Goal**: pause, step, jump and change speed.

**Independent test**: with snapshots 1 to 10, issue commands and check the sol shown.

- [ ] T014 [US2] Write failing tests US2 sc.1 to sc.4 in `tests/.../Scenarios/Us2ControlTests.cs`: step back from sol 3 shows sol 2 and the sol number reads 2; step back at the first sol changes nothing and raises no error; jump to sol 7 of 10 shows sol 7 paused; jump to sol 11 changes nothing and gives the "no such sol" message; speed change from 1 to 2 mid-playback keeps the accumulated time and later sols advance at the new rate without a restart; step back from `AtEnd` gives `Paused` (data-model.md `TimeLapseSession.Mode`, `TimeLapseSession.SpeedIndex`, `TimeLapseSession.Accumulated`; research R2; FR-002, FR-003, SC-006).
- [ ] T015 [US2] Run T014; confirm red.
- [ ] T016 [US2] Implement `Pause`, `StepBack`, `StepForward`, `JumpTo`, `SetSpeed` in `src/MarsTown.TimeLapse/TimeLapseSession.cs`; T014 green.

## Phase 5: User Story 3 - Return to the present safely (P2)

**Goal**: replay changes nothing; developer actions are refused with the time-lapse's own message; the way back shows the live colony.

**Independent test**: hash the database, repo files and snapshot folder before and after a replay.

- [ ] T017 [US3] Write failing tests US3 sc.2 in `tests/.../Constraints/GateTests.cs`: while a session is open, `TimeLapseGate.Check` refuses Mark Planned, Start new day, approve a merge and demolish a house (and any other permission-table action) with the fixed read-only message; it is not a permission-table result and is not Watney declining; after `Exit` the gate allows again and the narration line is "Time-lapse: back in the present."; a refusal writes no event (data-model.md `GateResult`; research R4; FR-008, SC-005).
- [ ] T018 [US3] Run T017; confirm red.
- [ ] T019 [US3] Implement `Exit` and `TimeLapseGate.cs` in `src/MarsTown.TimeLapse/`; T017 green. Note the one-line dispatcher addition for features 3 and 6 (proposal P3) in the report; do not edit their files.
- [ ] T020 [P] [US3] Write failing tests US3 sc.1 and sc.3 in `tests/.../Constraints/ReadOnlyTests.cs`: hash the colony database file, the repo working files and the snapshot folder, replay all sols (play, steps, jump, exit), hash again, expect zero differences; replay again with the snapshot files marked read-only and expect the same result; an agent report stored with the harness while the session plays is shown by the live colony after `Exit` (SC-003, FR-006, FR-007; research R3).
- [ ] T021 [P] [US3] Write failing test in `tests/.../Constraints/NoWriteReferenceTests.cs` that the `MarsTown.TimeLapse` assembly references neither the store project nor `Microsoft.Data.Sqlite` and no type in it calls a file-writing API (research R3 layer 1).
- [ ] T022 [US3] Run T020 and T021; confirm red where the stubs or references make them fail (if T020 passes at once, strengthen it by adding a deliberately writing fake source and show the test catches it, then remove the fake); fix any code that fails, green.

## Phase 6: User Story 4 - Few, missing or odd snapshots (P3)

**Goal**: clear states for zero and one snapshot; unavailable sols shown, never skipped.

**Independent test**: fixtures with zero, one, and several snapshots with one damaged.

- [ ] T023 [US4] Write failing tests US4 sc.1 to sc.5 and the gap edge case in `tests/.../Scenarios/Us4OddSnapshotTests.cs`: zero files give mode `Empty` and the "nothing to replay yet" line, no error; one file shows that sol with the note "only one sol is stored" and play has nothing to advance to; sol 4 unreadable (bad JSON, missing envelope, bad date, content sol not equal to the file name) is `Unreadable` and sols 3 and 5 still play; a `snapshot_version` above 1 is `NewerVersion` and the others play; a deleted file in the middle is `Missing`, not renumbered or skipped; sols 1, 2, 4 with a failed day leaving no file and no gap number show consecutive sols (data-model.md `SolEntry.Availability`, `SolEntry.Reason`, `SolEntry.Date`, `Timeline.Count`; research R5; FR-009, FR-010, FR-011, SC-004).
- [ ] T024 [US4] Run T023; confirm red.
- [ ] T025 [US4] Implement the availability rules in `src/MarsTown.TimeLapse/Timeline.cs` and `SolEntry.cs` (fixed `Reason` texts, not copied from files), the `Empty` mode and the one-sol note in `TimeLapseSession.cs` and the narration lines in `TimeLapseNarration.cs`; T023 green.
- [ ] T026 [US4] Write failing golden-image tests in `tests/.../Scenarios/Us4GoldenTests.cs` for `UnavailableSolScene` in each reason (`Missing`, `Unreadable`, `NewerVersion`), and the zero-snapshot and one-snapshot states; each must differ from a normal sol by shape and text, not color alone (FR-010, feature 4 FR-016). Run red, implement `src/MarsTown.Game/TimeLapse/UnavailableSolScene.cs` as shapes drawn by code (the placard form follows the style guide, or the approved mockup until it exists; do T028 first, the mockup gate, which also covers the placard), have the developer approve each image, store it under `tests/.../Golden/`; green.
- [ ] T027 [US4] Write the failing test (data not instructions) in `tests/.../Constraints/DataNotInstructionsTests.cs`: a snapshot whose agent text, label and date field hold text that looks like a command, a path or SQL appears only as label text in the scene, the ticker line shows only the parsed date, and the folder, database and session are unchanged (spec edge case; research R6, R7). If it passes at once, strengthen it until it can fail; run red, then fix.

## Phase 7: UI controls (developer gate first)

- [ ] T028 Developer gate: the panel mockup (play or pause, step back, step forward, jump to sol, speed, return to present, the sol number, unavailable placard) is made and approved before T029 starts (research P4). Record the approval date in this task when done. No code task here.
- [ ] T029 Write failing tests in `tests/.../Scenarios/PanelTests.cs` that each control calls the matching session method and shows the sol number as text, and that developer-action buttons show the gate message while a session is open (contracts/timelapse-api.md Panel); run red.
- [ ] T030 Implement `src/MarsTown.Game/TimeLapse/TimeLapsePanel.cs` (MonoGame, feature 4's project; the game loop calls `Tick` with frame time; return to present swaps the scene source back to the live colony); T029 green. Store the approved golden image of the panel.

## Phase 8: Polish and cross-cutting

- [ ] T031 Run `pwsh tools/check.ps1`, the quickstart steps in `quickstart.md`, and `node tools/check-md-links.mjs specs/013-time-lapse`.
- [ ] T032 Confirm every FR (FR-001 to FR-016) and every acceptance scenario maps to a named test (test names quote the story and scenario number); FR-001 is covered by T006 and T009 (no event replay exists: the library has no reference to the store, T021); FR-014 by the second project folder in T006; FR-015 by T020 (a replay deletes or prunes no snapshot file; the snapshot folder hash is unchanged); FR-016 by the 40-task building in T009. List any gap in the report.

## Dependencies and order

- Setup, Foundational, then US1. US2 and US3 need US1's session. US4 needs the Timeline from US1. UI controls (Phase 7) need US1 to US4 and the approved mockup (T028). Polish last.
- Test, red run, code is binding in every phase. Developer approval of each golden image comes before it is stored.
- Parallel: T002; T020 with T021 (different files); the golden approvals can be batched into one developer review.
- FR-001: T006, T009; FR-002: T014; FR-003: T014; FR-004: T009; FR-005: T009; FR-006: T020; FR-007: T020, T021; FR-008: T017; FR-009: T023; FR-010: T023, T026; FR-011: T023; FR-012: T013; FR-013: T012, T026; FR-014: T006; FR-015: T020; FR-016: T009.
- T028 (mockup approval) comes before T026 (placard) and T029; do it as soon as US1 is green, in parallel with Phases 4 and 5.

## Implementation strategy

MVP: Phases 1 to 3 (timeline, playback, scene, golden images, narration). Then step and jump, read-only, odd snapshots, and last the panel once its mockup is approved.
