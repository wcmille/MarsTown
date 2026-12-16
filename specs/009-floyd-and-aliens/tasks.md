---

description: "Task list for Floyd and Aliens (feature 009)"
---

# Tasks: Floyd and Aliens

**Input**: Design documents from `specs/009-floyd-and-aliens/` (plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md)

**Prerequisites**: feature 002 built (store, harness), features 003 to 005 built (model, map, presence), feature 008 built (Start new day, game test run) for T034 and T035 only.

**Tests**: REQUIRED (constitution III). Every code task is preceded by the test task that covers it, then a "run, see red for the right reason" task. Run with `powershell -NoProfile -File tools/check.ps1 -Only <test project>`. A test that is red only because a member does not exist is not red evidence: create the empty member first, then run.

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Setup

- [ ] T001 Create `src/MarsTown.Aliens` (library, net10.0, project reference to `MarsTown.Store`) and `tests/MarsTown.Aliens.Tests` (xUnit, references `MarsTown.Aliens`, links `tests/MarsTown.Store.Tests/Harness/*.cs` as in research R9); add both to `MarsTown.sln`; restore from the local cache only.
- [ ] T002 [P] Confirm `tools/check.ps1 -Only MarsTown.Aliens.Tests` builds clean (warnings as errors, format check) on the empty projects.

## Phase 2: Foundational - template v2 in the store (US4 sc.2, FR-012)

**Goal**: malformed alien data is rejected, by the tool and by direct insert; valid v2 reports are stored.

- [ ] T003 Write failing tests in `tests/MarsTown.Store.Tests/Scenarios/TemplateV2Tests.cs` for `contracts/report-template-v2.md`: v1 reports still stored; v2 `bug_found` with 3 bugs stored; rejected (store unchanged, reason names `detail`): count negative, count fractional, count not equal to the number of bugs, duplicate bug id, missing detail, description over 500 chars; `test_result` stored with batch, rejected for a result other than red or green, `bug` on a green entry, `unreadable` with results; `alien_closed` stored, rejected for a reason other than `lost`; `test_result` and `alien_closed` rejected in v1; template version 3 rejected naming accepted versions.
- [ ] T004 Write failing direct-insert tests in `tests/MarsTown.Store.Tests/Constraints/TemplateV2DirectInsertTests.cs` that the same bad rows are rejected by the database triggers with the same messages, and that the presence views (`v_latest_per_agent`, `v_on_feature`, `v_in_worktree`) ignore `test_result` and `alien_closed` events (a Floyd `test_result` after his `started` leaves "on it" unchanged; research R3).
- [ ] T005 Run T003 and T004; confirm red for the right reason (the rule is missing, not a member).
- [ ] T006 Implement template v2 in `src/MarsTown.Store/ReportValidator.cs`: accept version 2, new kinds, the detail rules of `contracts/report-template-v2.md` (field limits are in `contracts/report-template-v2.md`; the entity fields they feed are data-model.md `Alien.BugId`, `Alien.Description` and `Alien.Test`); T003 green.
- [ ] T007 Add the v2 row to `template_versions`, the kind CHECK additions, the BEFORE INSERT triggers and the view changes to `src/MarsTown.Store/Schema/schema.sql` (a migration for an existing database), with the validator's messages; T004 green.
- [ ] T008 Write the failing documentation test in `tests/MarsTown.Store.Tests/` (feature 002's SC-006 check: every kind and field in the validator appears in `docs/colony-report-template.md`), run it red, then update `docs/colony-report-template.md` and the `marstown --help` text with template v2; green.

**Checkpoint**: the store takes and checks alien reports.

## Phase 3: User Story 1 - Floyd finds bugs and the aliens attack (P1)

**Goal**: N reported bugs give N open aliens, Floyd at the attack site, and a drawable layout.

**Independent test**: a scripted Floyd report of three bugs gives three open aliens and Floyd AtSite.

- [ ] T009 [P] [US1] Write failing projector tests in `tests/MarsTown.Aliens.Tests/ProjectorTests.cs` (event rows built in memory) for US1 sc.1 to sc.3, SC-001 (N = 0, 1, 3 gives exactly N open aliens), FloydState (`Home`, `Hunting` on `started`, `AtSite` after a report of N > 0, `Home` after a report of 0, a second `started` while hunting ignored), keys by worktree and branch (FR-011), and a skipped row with a newer template version. Define empty `EventRow`, `Alien`, `AlienState`, `FloydState`, `AlienColony` and `AlienProjector.Project` (throwing `NotImplementedException`) first so the tests compile.
- [ ] T010 [US1] Run T009; confirm red because the projection returns nothing, not because a member is missing.
- [ ] T011 [US1] Implement `EventRow.cs`, `Alien.cs` (data-model.md `Alien.Id`, `Alien.State`, `Alien.Source`, `Alien.History`), `FloydState.cs`, `AlienColony.cs` and the `bug_found` and Floyd hunt part of `AlienProjector.cs` in `src/MarsTown.Aliens/`; T009 green.
- [ ] T012 [P] [US1] Write failing layout tests in `tests/MarsTown.Aliens.Tests/LayoutTests.cs` for US1 sc.4 and sc.5 and FR-016: 3 aliens give 3 shapes and label 3; 20 aliens give 12 shapes, label 20, and the colony still holds 20; order open, wounded, dead, closed (data-model.md `AlienSiteLayout`); no alien gives no shape and no label; the same input gives the same layout. Add empty `AlienSiteLayout.Build` first.
- [ ] T013 [US1] Run T012; confirm red; implement `src/MarsTown.Aliens/AlienSiteLayout.cs` (cap 12, count label, postures upright, tilted, flat, outline, `Stale`, worktree and branch on each shape); green.
- [ ] T014 [US1] GATE: ask the developer to approve a mockup of the alien attack site (3 aliens, and 12 shapes with label 20, all four states) before any drawing code (research R8). Do not start T015 until approved.
- [ ] T015 [US1] Write failing golden-image tests in `tests/MarsTown.Aliens.Tests/Golden/AttackSiteGoldenTests.cs` using feature 4's render-to-PNG test command: 3 open aliens (US1 sc.4) and 20 bugs (US1 sc.5); run red (no drawing); add the alien drawing to feature 4's UI project from the layout; the developer approves and stores the golden images; green.

**Checkpoint**: a report of N bugs shows N aliens at the site.

## Phase 4: User Story 2 - Wounded at red, dead at green (P1)

**Goal**: red wounds, green kills, no rule is skipped, Floyd goes home.

- [ ] T016 [P] [US2] Add failing tests to `tests/MarsTown.Aliens.Tests/ProjectorTests.cs` for US2 sc.1 to sc.5, SC-002 and A4/A6: red on the alien's test wounds it; red naming its bug id gives it the test and wounds it; green wounded to dead; green on an open alien changes nothing; a green for another bug leaves it open; repeated red stays wounded; all of Floyd's aliens dead gives `Home`; a dead alien whose test fails again gives a new alien with `Previous` set, the dead one kept; history has open, wounded, dead in order with times (data-model.md `Alien.History`, `Alien.Previous`).
- [ ] T017 [US2] Run T016; confirm red for the right reason.
- [ ] T018 [US2] Implement the `test_result` transitions in `src/MarsTown.Aliens/AlienProjector.cs` (data-model.md state transitions); T016 green.
- [ ] T019 [P] [US2] Add failing layout and golden tests for wounded and dead shapes (tilted with a cross, flat) in `tests/MarsTown.Aliens.Tests/LayoutTests.cs` and `Golden/`; run red; draw them in feature 4's UI project; developer approves the golden images; green.

## Phase 5: User Story 3 - Failing tests are aliens too (P1)

**Goal**: failing tests persist as aliens across sessions; one alien per test; stale and lost handled.

- [ ] T020 [P] [US3] Add failing tests to `tests/MarsTown.Aliens.Tests/ProjectorTests.cs` for US3 sc.1 to sc.5, FR-006, FR-007 and FR-014: a red result with no alien makes one wounded `FailingTest` alien; green kills it; a test named in Floyd's report and red later is one alien, not two; the same test name in two worktrees gives two aliens; a test never reported gives no alien (currency); `unreadable` from the game marks test-sourced aliens `Stale` without changing any state, a later readable game result clears it; a renamed test is a new alien and the old one stays; the latest event wins when agent and game disagree (A2); aliens of an earlier session are the same after re-projection.
- [ ] T021 [US3] Run T020; confirm red.
- [ ] T022 [US3] Implement failing-test aliens, matching by exact test name within one worktree and branch (research R5), `Stale` and `TrackedTests` in `src/MarsTown.Aliens/AlienProjector.cs` and `AlienColony.cs`; T020 green.
- [ ] T023 [P] [US3] Write failing tests in `tests/MarsTown.Aliens.Tests/Scenarios/LostAlienTests.cs` (real store, harness) for US3 sc.6 and A7: an open alien with no test is closed by `LostAlienCloser.Close` and shown `ClosedLost` with an `alien_closed` event in its history; an open alien with a test, a wounded alien and a dead alien are not closed; a matching red result recorded before Close keeps the alien; Close twice closes nothing the second time; the closed event is written with actor `commander` and agent `Colony` (contracts/aliens-library.md).
- [ ] T024 [US3] Run T023; confirm red; implement `src/MarsTown.Aliens/LostAlienCloser.cs` and the `alien_closed` transition in `AlienProjector.cs`; green.
- [ ] T025 [P] [US3] Add failing layout and golden tests for stale (hatched) and closed (outline) shapes; run red; draw them in feature 4's UI project; developer approves the golden images; green.

## Phase 6: User Story 4 - Alien events are kept (P2)

**Goal**: the history through the real store, newest-version rows skipped.

- [ ] T026 [US4] Write failing scenario tests in `tests/MarsTown.Aliens.Tests/Scenarios/AlienHistoryTests.cs` through the real store and `StoreEventReader`: a hunt, a report of 3 bugs, red, green script gives the expected `AlienColony` as JSON (US4 sc.1); a rejected malformed report leaves no alien (US4 sc.2); a store with no database gives an empty colony; a v1 `bug_found` is ignored; rows are read oldest first. Add an empty `StoreEventReader.Read` first.
- [ ] T027 [US4] Run T026; confirm red; implement `src/MarsTown.Aliens/StoreEventReader.cs` on feature 2's history query; green.

## Phase 7: Edge cases and polish

- [ ] T028 [P] Add failing tests in `tests/MarsTown.Aliens.Tests/ProjectorTests.cs` for edge cases not yet covered: a second hunt while hunting is ignored; a report of 20 keeps 20 aliens in the data; an unreadable store gives an empty colony and no exception; Floyd's presence expires per feature 5 (no expiry logic here). Add a test that `MarsTown.Aliens` references no process-starting or git-writing API (FR-013: it never runs Floyd, commits, merges or pushes; reflection over the assembly's referenced types). Run red, fix, green.
- [ ] T029 [P] Write the grayscale test (SC-004) in `tests/MarsTown.Aliens.Tests/Golden/GrayscaleTests.cs`: render open, wounded, dead and closed aliens, convert to grayscale and check the four shapes differ pixel-wise; run it, make it fail by drawing two states the same (deliberate break), revert, green.
- [ ] T030 Run `py tools/complexity.py src/MarsTown.Aliens`; split any method over 15.
- [ ] T031 Run `tools/check.ps1` (whole fast suite), then `tools/tdd_check.ps1`; every `feat:` commit needs a `Red:` line.
- [ ] T033 [P] Write a failing test in `tests/MarsTown.Aliens.Tests/Scenarios/FloydPlaceTests.cs` for FR-001, FR-005 and FR-010 using feature 3's place registry and feature 5's presence: `Hunting` puts Floyd out of his house wandering the town, `AtSite` puts him at the place of type alien attack site, `Home` puts him asleep in his house; run red; add the mapping from `FloydState` to feature 5's presence input (the smallest edit in feature 5's files, named in the report); green.
- [ ] T032 Walk through [quickstart.md](quickstart.md) against a fixture repo.

## Phase 8: Wiring to feature 008 (owed until 008 is built)

- [ ] T034 Write a failing scenario test in feature 008's scenario tests that a scripted Start new day with a fake test runner records the results as a `test_result` event with `source: game` (reds plus the greens of `AlienColony.TrackedTests`, or `unreadable`), run red, then call `LostAlienCloser.Close` from 008's Start new day sequence after the results are recorded and only for the commander; green. Edits 008's files; keep the change to the smallest.
- [ ] T035 Add the failing end-to-end scenario to `tests/MarsTown.Aliens.Tests/Scenarios/NewDayTests.cs`: an alien from a failing test shows after Start new day, an unreadable run marks it stale and keeps its state, an open alien with no test is closed; red, then green once T034 is in.

## Dependencies

- T001, T002 first. Phase 2 blocks everything else. US1 (T009-T015) first; US2 and US3 extend the same projector, so run them after US1 and one after the other (the same file). US4 (T026, T027) after US3. T014 gates T015, T019, T025, T029. Phase 8 after feature 008.
- Parallel: T009 and T012 (different files); T016 with T019; T020 and T023.

## Implementation strategy

MVP is Phase 1, 2 and US1 (Floyd's bugs shown as aliens). Then US2 (the Red-Green movement), US3 (failing tests, lost), US4, polish. Each checkpoint is shippable.
