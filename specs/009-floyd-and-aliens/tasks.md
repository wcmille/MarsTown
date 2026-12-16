---

description: "Task list for Floyd and Aliens (feature 009), re-scoped 2026-12-16 against 002-006, 008, 010 and 012"
---

# Tasks: Floyd and Aliens

**Input**: Design documents from `specs/009-floyd-and-aliens/` (plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md)

**Prerequisites**: all built: 002 (store, template v2, harness), 003 (model, contributor hook), 004 and 012 (`MarsTown.Scene`, golden tests), 005 (presence), 008 (Start new day, its ports T001-T036). Nothing is waited for except the developer's mockup and tile decisions, and only the drawing tasks (Phase 7) stop for them.

**Tests**: REQUIRED (constitution III). Every code task is preceded by the test task that covers it, then a "run, see red for the right reason" task. A test that is red only because a member does not exist is not red evidence: create the empty member (a stub that compiles and returns a wrong answer) first, then run. A test that passes at once because the code is built is a characterization test: break the code on purpose once, see it fail, revert. Run with `powershell -NoProfile -ExecutionPolicy Bypass -File tools/check.ps1 -Only <test project>`. Commits carry `Red:` lines.

**Golden rule**: no file in `tests/MarsTown.Game.Tests/Golden/*.png` is edited or deleted. New renders go to `Golden/candidates/` with the test skipped until the developer approves each image individually (as 004, 008 and 012). **[MOCKUP NEW]** marks a task that stops until the developer approves the alien-site detail mockup (research R8, D1).

**Organization**: by the plan's Red-Green order. Phases 1 to 6 need no mockup. All code goes into the new `MarsTown.Aliens` project, the existing `MarsTown.Scene` and `MarsTown.Game` projects, and the smallest edits in `MarsTown.Farm` (008) that the hand-offs need.

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Setup

- [x] T001 Create `src/MarsTown.Aliens` (library, net10.0, project references to `MarsTown.Store` and `MarsTown.Colony`; no reference to Farm, Scene or Game) and `tests/MarsTown.Aliens.Tests` (xUnit, references `MarsTown.Aliens`, `MarsTown.Colony` and `MarsTown.Store`, links `FixtureRepo.cs`, `JsonAssert.cs` and `TestClock.cs` from `tests/MarsTown.Store.Tests/Harness/` as `MarsTown.Farm.Tests` does, research R9); add both to `MarsTown.sln`; restore from the local cache only; no new package.
- [x] T002 [P] Run `tools/check.ps1 -Only MarsTown.Aliens.Tests`, `-Only MarsTown.Farm.Tests`, `-Only MarsTown.Scene.Tests` and `-Only MarsTown.Game.Tests`; confirm clean and green (skipped awaiting-approval tests are fine). Note the file list of `tests/MarsTown.Game.Tests/Golden/` so `git diff --stat -- tests/MarsTown.Game.Tests/Golden` can prove at the end that no approved image changed.

## Phase 2: Foundation - read the store, project the events (US4 sc.1 groundwork)

**Goal**: the events become rows, and rows fold into aliens.

- [x] T003 [P] Write failing tests in `tests/MarsTown.Aliens.Tests/Scenarios/StoreEventReaderTests.cs` through the real store (fixture repo, linked harness): a Floyd `started`, a `bug_found` v2 with 3 bugs, a `test_result` (agent and game) and an `alien_closed` are read back oldest first as `EventRow`s with parsed `Detail`; Floyd's `started` and `done` are read but another agent's `started` is not; a version 1 `bug_found` (no detail) is read and kept for the projector to ignore; a row with a newer template version is skipped; a store that cannot be read gives an empty list and no exception (contracts/aliens-library.md). Add an empty `EventRow` and `StoreEventReader.Read` (returning an empty list) first so the tests compile.
- [x] T004 Run T003; confirm red because rows are missing, not because a member is missing; implement `src/MarsTown.Aliens/EventRow.cs` and `StoreEventReader.cs` on `ColonyStore.History` (one query per kind, merged by id); green.

## Phase 3: User Story 1 - Floyd finds bugs and the aliens attack (P1)

**Goal**: N reported bugs give N open aliens, Floyd's hunt state, a capped layout and a colony JSON section. No drawing yet.

**Independent test**: a scripted Floyd report of three bugs gives three open aliens and Floyd `AtSite`.

- [x] T005 [P] [US1] Write failing projector tests in `tests/MarsTown.Aliens.Tests/ProjectorTests.cs` (event rows built in memory) for US1 sc.1 to sc.3, SC-001 (N = 0, 1, 3 gives exactly N open aliens), FloydState (`Home`, `Hunting` on `started`, `AtSite` after a report of N > 0, `Home` after a report of 0 and after `done`, a second `started` while hunting or at the site ignored), ids `<event id>-<index>` (A3), keys by worktree and branch (FR-011, the same bug id in two worktrees gives two aliens), and a version 1 `bug_found` ignored. Define empty `Alien`, `AlienState`, `FloydState`, `AlienColony` and `AlienProjector.Project` (returning an empty colony) first.
- [x] T006 [US1] Run T005; confirm red because the projection returns nothing; implement `Alien.cs` (data-model.md `Alien`), `FloydState.cs`, `AlienColony.cs` and the `bug_found` and hunt part of `AlienProjector.cs`; green.
- [x] T007 [P] [US1] Write failing layout tests in `tests/MarsTown.Aliens.Tests/LayoutTests.cs` for US1 sc.4 and sc.5 and FR-016: 3 aliens give 3 shapes and label 3; 20 aliens give 12 shapes, label 20 and the colony still holds 20; order open, wounded, dead, closed, newest first inside each (data-model.md `AlienSiteLayout`); postures upright, tilted, flat, outline; the label counts open and wounded only; no alien gives no shape and no label; the same input gives the same layout. Add a stub `AlienSiteLayout.Build` first.
- [x] T008 [US1] Run T007; confirm red; implement `src/MarsTown.Aliens/AlienSiteLayout.cs`; green.
- [x] T009 [P] [US1] Write failing tests in `tests/MarsTown.Aliens.Tests/ContributorTests.cs` (fixture repo and store, `ColonyOpener.Open` with the contributor, as `CarolContributor`'s tests do) for contracts/aliens-colony-json.md: after a report of 3 bugs the colony JSON has the `aliens` key with `floyd` `at_site`, `count` 3, `open_wounded` 3, 3 shapes and 3 `alien` objects in place `alien-attack-site`; with no alien and Floyd home the key is absent and the colony JSON equals the one without the contributor; `floyd` `hunting` after `started` alone (key present, no shapes); 20 bugs give 12 shapes, `count` 20; a store that cannot be read adds nothing and no warning (the reader gives no rows, T003 and contracts/aliens-library.md; 003's `contributor-failed` still catches anything else that throws); the contributor writes nothing to the store. Add a stub `AlienContributor` first.
- [x] T010 [US1] Run T009; confirm red; implement `src/MarsTown.Aliens/AlienContributor.cs` (`SetTopLevel("aliens", ...)`, `AddObject`); green.

**Checkpoint**: a report of N bugs gives N aliens, Floyd's state and the colony JSON section.

## Phase 4: User Story 2 - Wounded at red, dead at green (P1)

**Goal**: red wounds, green kills, no rule is skipped, Floyd goes home.

- [x] T011 [P] [US2] Add failing tests to `ProjectorTests.cs` for US2 sc.1 to sc.5, SC-002, A4 and A6: red on the alien's test wounds it; red naming its bug id gives it the test and wounds it; green wounded to dead; green on an open alien changes nothing; a green for another bug leaves it open; repeated red stays wounded; all of Floyd's aliens dead gives `Home`; a dead alien whose test fails again gives a new alien with `Previous` set, the dead one kept; the history has open, wounded, dead in order with times (data-model.md `Alien.History`).
- [x] T012 [US2] Run T011; confirm red for the right reason; implement the `test_result` transitions in `AlienProjector.cs` (data-model.md state transitions); green.

## Phase 5: User Story 3 - Failing tests are aliens too (P1)

**Goal**: failing tests persist as aliens across sessions; one alien per test; stale and lost handled; the 008 hand-offs.

- [x] T013 [P] [US3] Add failing tests to `ProjectorTests.cs` for US3 sc.1 to sc.5, FR-006, FR-007 and FR-014: a red result with no alien makes one wounded `FailingTest` alien with id `<event id>-t<index>`; green kills it; a test named in Floyd's report and red later is one alien, not two; the same test name in two worktrees gives two aliens; a test never reported gives no alien (currency); `unreadable` from the game marks test-sourced aliens `Stale` without changing any state, a later readable game result clears it; a renamed test is a new alien and the old one stays; the latest event wins when agent and game disagree (A2); aliens of an earlier session are the same after re-projection; `TrackedTests` names the tests of open-with-test, wounded and stale aliens.
- [x] T014 [US3] Run T013; confirm red; implement failing-test aliens, matching by exact full test name within one worktree and branch (research R5), `Stale` and `TrackedTests` in `AlienProjector.cs` and `AlienColony.cs`; green.
- [x] T015 [P] [US3] Write a failing test in `tests/MarsTown.Aliens.Tests/Scenarios/TestNameTests.cs`: parse a small TRX fixture with 008's `TrxParser` (the `MarsTown.Farm` project is referenced by this test project only for this test; if that reference is unwanted, copy the TRX text and the expected name instead) and check that the name it gives for a test is the one a `test_result` with that name moves an alien on (research R5, A9). Run red (the fixture alien is not moved) and green once T014 is in; if it passes at once, break the match once on purpose and revert.
- [x] T016 [P] [US3] Write failing tests in `tests/MarsTown.Aliens.Tests/Scenarios/LostAlienTests.cs` (real store, harness) for US3 sc.6, A7 and contracts/aliens-library.md: `new LostAlienCloser(store, clock).Close()` closes an open alien with no test and returns its id; the alien shows `ClosedLost` with the `alien_closed` event in its history; an open alien with a test, a wounded alien and a dead alien are not closed; a matching red result recorded before the call keeps the alien; an alien reported after the game's latest run is not closed until the next day (R6); a second call closes nothing; the event is written with actor `commander`, agent `MarsTown`, `detail.reason` `lost`; with nothing to close no event is written. Add a stub `LostAlienCloser` first.
- [x] T017 [US3] Run T016; confirm red; implement `src/MarsTown.Aliens/LostAlienCloser.cs` and the `alien_closed` transition in `AlienProjector.cs`; green.
- [x] T018 [P] [US3] Write a failing test in `tests/MarsTown.Farm.Tests/Scenarios/TestResultEventTests.cs` (008's file; the smallest edit): a run with one red test that is not tracked and one green tracked test records both; a green test that is not tracked is not recorded; an unreadable run records no results (research R13, FR-015). Run it red against 008's current filter (`tracked.Contains`).
- [x] T019 [US3] Change `NewDay.RecordTestResult` in `src/MarsTown.Farm/Days/NewDay.cs` to record every red result plus the green results of tracked tests, capping the red list so the event stays under the 64 KiB report limit and adding a message when it is capped; T018 green; the other 008 tests stay green. Note the changed rule in `specs/008-farm-and-sols/data-model.md` ("results limited to tests with an active alien") and `contracts/ports.md` (docs, with the code).
- [x] T020 [P] [US3] Write failing tests in `tests/MarsTown.Farm.Tests/Scenarios/AlienAdaptersTests.cs` for 008 T037: `TrackedTestsAdapter` returns the `AlienColony.TrackedTests` of the store's events; `LostAlienCloserAdapter.Close()` calls `LostAlienCloser.Close()` and writes the events; a throwing store reaches `NewDay` as a message and does not stop the day (already covered by `LostAlienCloserTests`; add one real-store case). Add stubs first.
- [x] T021 [US3] Run T020; confirm red; implement `src/MarsTown.Farm/Adapters/LostAlienCloserAdapter.cs` and `TrackedTestsAdapter.cs` (add the project reference from `MarsTown.Farm` to `MarsTown.Aliens`; research R7 and D8 say where the developer may prefer them); green. Then tick 008's T037 in `specs/008-farm-and-sols/tasks.md` and update its Status line and the `specs/README.md` row (docs, in the same commit).
- [x] T022 [US3] Add the end-to-end scenario to `tests/MarsTown.Aliens.Tests/Scenarios/NewDayTests.cs` (real store, 008's `NewDay` with a fake test runner, the adapters): a red test with no alien becomes a wounded failing-test alien after Start new day; its green on the next day kills it; an unreadable run marks it stale and keeps its state; an open alien with no test is closed; a refused or failed day changes nothing. Red until T019 and T021 are in, then green.

**Checkpoint**: aliens follow reds and greens; Start new day closes the lost ones.

## Phase 6: User Story 4 - Alien events are kept (P2)

**Goal**: the history through the real store.

- [ ] T023 [US4] Write failing scenario tests in `tests/MarsTown.Aliens.Tests/Scenarios/AlienHistoryTests.cs` through the real store and `StoreEventReader`: a hunt, a report of 3 bugs, red, green script gives the expected `AlienColony` as JSON (US4 sc.1, `JsonAssert`); a malformed `bug_found` (count 2 with one bug) is rejected by the store and no alien appears (US4 sc.2, a characterization of 002; break the rule once on purpose); a store with no database gives an empty colony; the same events read twice give equal colonies; two worktrees keep separate aliens.
- [ ] T024 [US4] Run T023; fix only what is red (the reader or the projector); green.

## Phase 7: The scene and the drawing

**Goal**: the colony JSON section is read by the scene; the site, shapes and label are drawn; Floyd stands at the site; goldens wait for approval.

- [ ] T025 [P] Write failing tests in `tests/MarsTown.Scene.Tests/ColonyReaderTests.cs` (or a new `Scenarios/AlienSiteReaderTests.cs`): the reader fills `ColonyView.Alien` (`AlienSiteView`) from the `aliens` section of a JSON fixture; a missing key, a wrong type or a malformed shape gives no site and no exception; unknown extra keys are ignored; more than 12 shapes are cut to the first 12 and the count stays. Add the empty `AlienSiteView` first; run red; extend `ColonyView.cs` and `ColonyReader.cs`; green. No drawing.
- [ ] T026 [P] Write failing ticker tests in `tests/MarsTown.Scene.Tests/Scenarios/Us5TickerTests.cs` style: a `test_result` row reads "reported test results" and an `alien_closed` row "closed a lost alien" (source named as for other kinds; text from fixed verbs, never report text, FR-011 of 004); `bug_found` is unchanged. Run red; add the two verbs to `Ticker.Verbs`; green. (Not a drawing; no mockup.)
- [ ] T027 GATE [MOCKUP NEW]: ask the developer to approve a detail mockup of the alien site (research R8): a site with 3 open aliens; 12 shapes with the label 20; one alien in each of the five states (open, wounded, dead, closed as lost, stale hatched); Floyd under attack, at rest and going home; a grayscale strip showing the four shapes differ; the label text. Existing: the concept board `docs/mockups/2026-12-16/colony.png` (the idea only). Also ask for the site's tile (D2: down and right per `docs/style-guide/map.md`). Do not start T028 to T036 until approved.
- [ ] T028 [P] [MOCKUP] Write failing scene tests in `tests/MarsTown.Scene.Tests/Scenarios/AlienSiteTests.cs`: with no `aliens` section nothing of the site is drawn and the scene equals today's scene, primitive for primitive (R15; also proves no approved golden changes); with 3 open aliens, parts `alien_site` (ground), three `alien_open` bodies and a `alien_count` label reading 3; wounded is `alien_wounded` with a `alien_cross` mark; dead is `alien_dead` lying flat; closed is `alien_closed` outline only; stale adds the `alien_stale` hatch (`Hatch.cs`); 12 shapes and the label 20 for 20 aliens; shapes follow the order and `slot`; `Layout.AlienSiteTile` per the approved mockup; the scene is a pure function (equal input gives an equal `Scene`).
- [ ] T029 [MOCKUP] Run T028; confirm red; add `Layout.AlienSiteTile` and `src/MarsTown.Scene/SceneBuilder.Aliens.cs` (the site, the shapes, the label; hover and tooltip show worktree and branch as 004's `Tooltip` does); green.
- [ ] T030 [P] [MOCKUP] Add to `tests/MarsTown.Scene.Tests/NotByColorAloneTests.cs` style a check that with every color set equal the open, wounded, dead and closed shapes still give four different primitive signatures (FR-009, SC-004). Run it; if it passes at once, set two postures equal on purpose, see it fail, revert.
- [ ] T031 [P] [MOCKUP] Write failing scene tests for Floyd at the site (research R14, FR-001, FR-002, FR-005, FR-010): a presence row for Floyd with place `alien-attack-site` and a working animation draws his figure at the site's standing spot and not at his house; a walking row from his house to the site, and from the site home, is placed on the line between the two spots by the time; a sleeping row stays at the house; a figure at any other non-building place (the farm) still draws at its house (unchanged). Run red; extend `SceneBuilder.Presence.cs` (the figure spot and `WalkEnds` learn the site); the existing presence tests and goldens stay green.
- [ ] T032 [MOCKUP] Write failing golden tests in `tests/MarsTown.Game.Tests/AlienGoldenTests.cs` rendering through `SceneImage`: 3 open aliens (US1 sc.4); 20 bugs, 12 shapes, label 20 (US1 sc.5); the five states together; Floyd at the site. Run red (no image); render each to `Golden/candidates/alien-<name>.png` and mark each test `Skip = "awaiting developer approval of the candidate image in Golden/candidates/alien-<name>.png"`; the developer approves each image individually (D3) by moving it up and removing the Skip.
- [ ] T033 [MOCKUP] Write the grayscale golden-style test (SC-004) in `AlienGoldenTests.cs`: render the five states, convert to grayscale and check the open, wounded, dead and closed shapes differ pixel-wise; make it fail by drawing two states the same (deliberate break), revert, green.

## Phase 8: Wiring and polish

- [ ] T034 Write a failing test in `tests/MarsTown.Game.Tests/ColonyContractTests.cs` style (a fixture repo with Floyd's reports): `FolderSource`'s colony JSON contains the `aliens` section and `MapSession` builds a scene with the site; with no alien the scene equals today's. Run red; register `AlienContributor` in `src/MarsTown.Game/FolderSource.cs` beside `PresenceContributor` (and beside Carol's if 010 T044 has registered it; smallest edit, named in the report); green. Without T027 approved the site may draw as the primitives of T029 only once T029 is in; the registration itself needs no drawing.
- [ ] T035 [P] Add the FR-013 test in `tests/MarsTown.Aliens.Tests/NoSideEffectsTests.cs`: `MarsTown.Aliens` references no process-starting or git API (reflection over its referenced types, as `MarsTown.Carol.Tests` `NoGitWriteTests` and 008's `NoNetworkTests` style) and its contributor and projector never write to the store (a store opened read-only gives the same result). Run; if it passes at once, add a forbidden reference on purpose, see it fail, revert.
- [ ] T036 [P] Docs (after T027 approval for the first item): fill `docs/style-guide/aliens.md` from the approved mockup (states, postures, the site, the 12 cap, the label, grayscale rule); add three lines to `docs/Agent_Project.md` "Report to the colony" for Floyd (`bug_found` v2 with count and bugs, `test_result` red then green, the full test name; R12) in the same plain style; mention `docs/colony-report-template.md` conventions only if a rule changed. Regenerate the HTML mirrors: `dotnet run --project src/MarsTown.Docs.Cli -- generate`, then `tools/check.ps1` for the docs checks. Do not edit `.claude/agents/*.md` (the developer decides Floyd's file, D7).
- [ ] T037 Run `py tools/complexity.py src/MarsTown.Aliens` and the changed files in Scene and Farm; split any method over 15.
- [ ] T038 Run `tools/check.ps1` (whole fast suite), then `tools/tdd_check.ps1`; every `feat:` commit needs a `Red:` line; confirm `git diff --stat -- tests/MarsTown.Game.Tests/Golden` shows no approved image changed (SC-008 style).
- [ ] T039 Walk through [quickstart.md](quickstart.md) against a fixture repo and, once a candidate is approved, the game window.
- [ ] T040 Update `specs/009-floyd-and-aliens/spec.md` History with what was built, the `specs/README.md` row and `specs/roadmap.md` if the order changed; record the owed approvals (T027, T032) in the Status line.

## Dependencies

- T001, T002 first. T003 and T004 before everything that reads the store. US1 (T005-T010) first; US2 (T011-T012) and US3 (T013-T014, T016-T017) extend the same projector, so run them one after the other (the same file). T018 to T022 (008 hand-offs) after T014 and T017. US4 (T023-T024) after US3. T025 and T026 need no mockup and can run any time after T010. T027 gates T028 to T033; T029 needs the tile from T027. T034 after T010 (registration) and gets its drawing once T029 is in. T036 after T027.
- Parallel: T005 with T007 and T009 (different files); T011 with nothing in the same file; T013 with T016, T018 and T020 (different files); T025 with T026; T028, T030 and T031 (different files) after T027.

## Implementation strategy

MVP is Phases 1 to 5: the aliens exist as data, follow reds and greens, close when lost, and are in the colony JSON, with Start new day wired through 008's ports. Then US4, the reader and ticker verbs, then (after the mockup) the drawing, Floyd at the site, the golden candidates and the docs. Each checkpoint is shippable; the drawing waits for the developer's mockup and candidate approvals and blocks nothing before it.
