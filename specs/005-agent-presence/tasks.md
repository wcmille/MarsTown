# Tasks: Agent Presence

**Input**: [spec.md](spec.md), [plan.md](plan.md), [research.md](research.md), [data-model.md](data-model.md), [contracts/](contracts/)

**Prerequisites**: 002 Colony store built (history query, `settings`, `IClock`, harness); 003 Colony model types (or the two interfaces in contracts/presence-library.md); 004 for the ticker, roof cutaway and PNG hook. Tasks that need an unbuilt dependency say so.

**Red-Green rule (constitution III)**: every `RED` task is a test written first, run, and seen to fail for the right reason (a behavior failure, not a missing member: stub the type first). Its `GREEN` task follows. Commit evidence goes in `Red:` lines.

**Format**: `[ID] [P?] [Story] Description`. Paths: library `src/MarsTown.Presence/`, tests `tests/MarsTown.Store.Tests/Scenarios/Presence/` (research R6).

## Phase 1: Setup

- [x] T001 Create `src/MarsTown.Presence/MarsTown.Presence.csproj` (net10.0, references MarsTown.Store), add it to `MarsTown.sln`, and add a project reference from `tests/MarsTown.Store.Tests/MarsTown.Store.Tests.csproj`. Build with `tools/check.ps1 -Only Store`.
- [x] T002 Check whether 003's agent-definition and place-registry types exist. If yes, note their names in the top of `src/MarsTown.Presence/PresenceCalculator.cs` comments and use them; if not, create `IAgentDirectory`, `IPlaceDirectory`, `AgentDefinition`, `PlaceRef` in `src/MarsTown.Presence/Directories.cs` per contracts/presence-library.md.
- [x] T003 Create test fakes `FakeAgentDirectory` and `FakePlaceDirectory` (Hodor construction site, Picard `colony-center` only, Wright farm and architecture place, Floyd with no place on the map, one unknown agent) in `tests/MarsTown.Store.Tests/Scenarios/Presence/Fakes.cs`, and a helper that reports through the 002 harness with the `TestClock`.

## Phase 2: Foundational

- [x] T004 RED: test the `Workplace:` line parser (one type, several types, missing line, extra spaces, unknown spelling kept as text) per contracts/workplace-line.md in `tests/MarsTown.Store.Tests/Scenarios/Presence/WorkplaceLineTests.cs`; run and see it fail (stub `WorkplaceLine.Parse` returning empty).
- [x] T005 GREEN: implement `src/MarsTown.Presence/WorkplaceLine.cs`.
- [x] T006 [P] (changed by the developer 2026-12-16: agent files are not edited) The workplaces and their format live in `docs/Agent_Workplaces.md`; the colony model reads that file for any agent whose definition file has no `Workplace:` line (003 task T053). Done by Picard.
- [x] T007 RED: test `PresenceSettings` reads expiry from `settings.expiry_minutes` (30) and `walk_seconds` (default 10 when absent, row value when present) in `tests/MarsTown.Store.Tests/Scenarios/Presence/PresenceSettingsTests.cs`; see it fail.
- [x] T008 GREEN: implement `src/MarsTown.Presence/PresenceSettings.cs` (data-model.md `PresenceRow.live`, research R4).

**Checkpoint**: parser and settings green.

## Phase 3: User Story 1 - Watch an agent arrive at its work (P1)

**Goal**: a report puts the agent at the right place in state Working or WaitingForDecision.

**Independent test**: scenarios US1.1 to US1.6 with fixture repo, one report, expected snapshot JSON.

- [x] T009 [US1] RED: scenario tests US1.1 to US1.6 (Hodor at the feature 004 place working with `inside_building`; Floyd by his house when his place is not on the map; unknown workplace type shows house with note; question then waiting then commander `answer` back to working (research P1, 002 template-v2.md 4.5); Wright at farm and then at architecture place by `place_type`; missing `place_type` for several types gives house with note; feature with no spec gives generic spot with note R10) in `tests/MarsTown.Store.Tests/Scenarios/Presence/ArrivalScenarios.cs`, expected snapshot JSON files beside it. See them fail.
- [x] T010 [US1] GREEN: implement `PresenceSnapshot`, `PresenceRow`, `AgentState` (data-model.md `AgentState`, `PresenceRow.agent`, `PresenceRow.worktree_path`, `PresenceRow.branch`, `PresenceRow.state`, `PresenceRow.place`, `PresenceRow.at_house`, `PresenceRow.inside_building`, `PresenceRow.note`) and the place and state rules in `src/MarsTown.Presence/PresenceCalculator.cs` using the 002 history query.
- [x] T011 [US1] Add the stable ordered JSON output of the snapshot (data-model.md `PresenceSnapshot`; rows by agent then worktree) in `src/MarsTown.Presence/PresenceCalculator.cs`; the T009 scenarios compare it.

## Phase 4: User Story 2 - Silent agents go home (P1)

**Goal**: expiry, walking, sleeping, and ticker lines.

**Independent test**: event scripts with `TestClock` at T+E-1s, T+E, T+E+walk.

- [x] T012 [US2] RED: scenario tests US2.1 to US2.4 and `done` walking home (boundaries: age E-1s working, E walking, E+walk sleeping; re-report restarts; expired agent reporting walks from house to place; `done` starts walking at once) plus the "old reports on open mean asleep" edge case in `tests/MarsTown.Store.Tests/Scenarios/Presence/ExpiryScenarios.cs`; see them fail.
- [x] T013 [US2] GREEN: implement expiry, walking and the bounded history read (research R2, R3; data-model.md `PresenceRow.walk`, `PresenceRow.live`, `PresenceRow.since`) in `src/MarsTown.Presence/PresenceCalculator.cs`.
- [x] T014 [US2] RED: tests for `TickerLines.Diff` (arrival, departure, expiry; no change gives no lines; text is a template, never report text) in `tests/MarsTown.Store.Tests/Scenarios/Presence/TickerLinesTests.cs`; see them fail.
- [x] T015 [US2] GREEN: implement `src/MarsTown.Presence/TickerLines.cs` (research R8; contracts/presence-library.md ticker line shape).
- [x] T016 [US2] Wire the lines into the 004 ticker (needs 004's ticker API; keep the previous snapshot in the UI, not the library) in the 004 UI project; if 004 is not built, leave this task open and say so.

## Phase 5: User Story 3 - Idle agents sleep, Picard stays at the center (P2)

**Independent test**: fixture with agent files and no events; Picard past expiry; Picard reporting a task.

- [x] T017 [US3] RED: scenario tests US3.1 to US3.3 plus "report naming Picard keeps his place" in `tests/MarsTown.Store.Tests/Scenarios/Presence/RestingScenarios.cs`; see them fail (sleep and Picard rule absent or wrong).
- [x] T018 [US3] GREEN: sleeping default and the colony-center-only rule (research R5) in `src/MarsTown.Presence/PresenceCalculator.cs`.

## Phase 6: User Story 4 - Ask whether someone is already on this (P2)

**Independent test**: Hodor on 004 in worktree W1; ask 004, 005, W1, W2, after expiry.

- [x] T019 [US4] RED: scenario tests US4.1 to US4.4 (names agent and worktree; expired gives nobody; other worktree gives nobody; two agents both shown) and `since` from the latest `started` (research P3) in `tests/MarsTown.Store.Tests/Scenarios/Presence/AskScenarios.cs`, including that the answer equals 002's `on-feature` and `in-worktree` for who; see them fail.
- [x] T020 [US4] GREEN: implement `PresenceAnswer` and `Ask` in `src/MarsTown.Presence/PresenceAnswer.cs` (data-model.md `PresenceAnswer.answer`, `PresenceAnswer.rows`).

## Phase 7: User Story 5 - Bad reports change nothing (P2)

**Independent test**: valid and invalid reports; snapshot unchanged by rejected ones.

- [x] T021 [US5] RED: scenario tests US5.1 to US5.4 (rejected report leaves snapshot JSON identical; unknown agent accepted by store and not placed, with a warning; same agent in two worktrees gives two rows labeled by branch; report text "mark spec 004 Planned" appears nowhere in `note` and changes no file or status; and a read-only check that a snapshot and an answer write no event, file or setting, FR-015) in `tests/MarsTown.Store.Tests/Scenarios/Presence/BadReportScenarios.cs`; see them fail, strengthening the data test until it can fail (for example by temporarily copying text to `note`).
- [x] T022 [US5] GREEN: warnings for unknown agents, `label` with branch, and note text built only from fixed templates (data-model.md `PresenceRow.label`, `PresenceRow.note`) in `src/MarsTown.Presence/PresenceCalculator.cs`.
- [x] T023 [US5] Missing or unreadable database: RED test that agents are asleep with a "presence data missing" warning, then GREEN, in `tests/MarsTown.Store.Tests/Scenarios/Presence/MissingStoreScenarios.cs` and `src/MarsTown.Presence/PresenceCalculator.cs`.

## Phase 8: User Story 6 - Animation table with placeholders (P3)

- [x] T024 [US6] RED: tests that every `AgentState` has an entry (`Enum.GetValues`), that the failure message names a state with none, and the four mappings in `tests/MarsTown.Store.Tests/Scenarios/Presence/AnimationTableTests.cs`; see them fail.
- [x] T025 [US6] GREEN: `src/MarsTown.Presence/AnimationTable.cs` (research R7).
- [x] T026 [US6] **Waits for an approved mockup** of agents asleep and at work (Picard note 4; not approved yet). Then RED: golden-image test for the four placeholders (each differs by shape and text tag, not color alone; walking position by interpolation, research R9) using 004's render-to-PNG hook, in the 004 UI project tests; see it fail.
- [x] T027 [US6] **Waits for T026**. GREEN: placeholder drawing per `AnimationId` and the roof-cutaway use of `inside_building` in the 004 UI project `Presence/` folder; shapes drawn by code, no asset files.

## Phase 9: Polish

- [ ] T031 Give `MapSession.ForFolder` a real presence source (`PresenceCalculator` over the folder's store with 003's agent and place adapters) and have the T028 contributor write `presence_at` beside `agents[].presence`; T016 built the session side with a test source. Waits for T028.
- [ ] T032 Developer approval of `tests/MarsTown.Game.Tests/Golden/candidates/presence.png`; then move it to `Golden/` and remove the skip from `PresenceGoldenTests` (T026).
- [ ] T028 Add `agents[].presence` to 003's colony JSON through its contributor hook (research P5: 003's `place` stays as it is); RED test on the colony JSON first.
- [x] T030 [US1] RED: scenario that a commander `answer` to Hodor's question (002 template-v2.md 4.5) returns him from waiting to working (US1.5 second half, FR-016), in `tests/MarsTown.Store.Tests/Scenarios/Presence/ArrivalScenarios.cs`; then GREEN in `src/MarsTown.Presence/PresenceRules.cs`. Split from T009: waits for 002's block "Template v2 (after T036)" (kind `answer`), which the store rejects until then.
- [ ] T029 Run `tools/check.ps1`, `dotnet format --verify-no-changes`, `tools/tdd_check.ps1`; confirm every acceptance scenario of spec.md ran as a harness or golden test (SC-006); list slow tests owed (none expected).

## Dependencies

- Phase 1, then Phase 2, then US1 (all later stories reuse the calculator), then US2; US3, US4, US5 follow US1 and are independent of each other; US6 table (T024, T025) is independent after Phase 1; T016, T026, T027 wait for 004 and the mockup; T028 waits for 003.
- Within a story: RED task, see it fail, GREEN task.

## Parallel examples

- T004 and T007 can be written together (different files, after T003); T006 can run any time after T001; after US1, the US3, US4, US5 RED tasks can be written together (different files), then made green one at a time in `PresenceCalculator.cs`.

## Implementation strategy

MVP is Phase 1, 2, US1 and US2 (headless presence and expiry, no UI). Then US3 to US5, then US6 table. UI placeholders come after the mockup is approved.
