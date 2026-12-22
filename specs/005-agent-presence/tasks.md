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

- [x] T031 Give `MapSession.ForFolder` a real presence source (`PresenceCalculator` over the folder's store with 003's agent and place adapters) and have the T028 contributor write `presence_at` beside `agents[].presence`; T016 built the session side with a test source. Waits for T028.
- [x] T032 Developer approval of `tests/MarsTown.Game.Tests/Golden/candidates/presence.png`; then move it to `Golden/` and remove the skip from `PresenceGoldenTests` (T026).
- [x] T028 Add `agents[].presence` to 003's colony JSON through its contributor hook (research P5: 003's `place` stays as it is); RED test on the colony JSON first.
- [x] T030 [US1] RED: scenario that a commander `answer` to Hodor's question (002 template-v2.md 4.5) returns him from waiting to working (US1.5 second half, FR-016), in `tests/MarsTown.Store.Tests/Scenarios/Presence/ArrivalScenarios.cs`; then GREEN in `src/MarsTown.Presence/PresenceRules.cs`. Split from T009: waits for 002's block "Template v2 (after T036)" (kind `answer`), which the store rejects until then.
- [x] T029 Run `tools/check.ps1`, `dotnet format --verify-no-changes`, `tools/tdd_check.ps1`; confirm every acceptance scenario of spec.md ran as a harness or golden test (SC-006); list slow tests owed (none expected).

## Phase 10: Agents sleep inside their houses (US7, added 2026-12-16)

The developer's decisions of 2026-12-16 (FR-017 to FR-023, SC-007, research R11 to R16). The data side (T034 to T038) needs the developer's yes to D2 and no mockup; the drawing side waits for T033. None of these tasks is done. Paths: library `src/MarsTown.Presence/`, store scenarios `tests/MarsTown.Store.Tests/Scenarios/Presence/`, scene `src/MarsTown.Scene/`, scene tests `tests/MarsTown.Scene.Tests/Scenarios/Presence/`.

- [x] T033 [US7] **Mockup gate** (approved by the developer 2026-12-16, "These look like we discussed. I approve."; D2 yes, D3 leave; one figure per house, panel 2 superseded): the board `docs/mockups/2026-12-16/Sleeping.dc.html` and `sleeping.png` is drawn (one sleeper with the roof cut away, an empty house, several in one house, walking home and arriving, Picard, hover text, unreadable and stale houses, a grayscale check; guesses G1 to G9, decisions D2 and D3). Owed: the developer approves the board or changes it, and answers D2 (a sleeper per worktree for 60 minutes) and D3 (agents with no presence rows). T039 to T049 do not start before it. When approved, record it in `docs/mockups/README.md` and `docs/style-guide/agents.md`.
- [x] T034 [P] [US7] RED (D2): in `PresenceSettingsTests.cs` add: `sleep_minutes` absent gives 60; a row of 15 gives 15; a non-numeric, zero or negative row gives 60. Add the `SleepMinutes` member returning 0 first so the test compiles; run red because the value is wrong.
- [x] T035 [US7] GREEN: implement `SleepMinutes` in `src/MarsTown.Presence/PresenceSettings.cs` (read like `walk_seconds`).
- [x] T036 [US7] RED (D2): scenarios in `tests/MarsTown.Store.Tests/Scenarios/Presence/SleeperScenarios.cs` through the harness and `TestClock`: (a) Hodor in W1 and W2, W1 `done` at T and W2 working: at T+walk W1 has a sleeping row (labelled by branch, `at_house`, `live` false, since T+walk) and W2 its working row; (b) the boundary: at walk end + 60 minutes minus one second W1's row is kept, at 60 minutes it is gone (A1 reading: age at or past the window is out); (c) no sibling awake or walking: exactly one unlabelled sleeping row, whatever the window; (d) a silent worktree (expiry) is Sleeping from expiry + walk and kept for the window while a sibling is awake; (e) three worktrees: rows ordered by agent then path, one labelled row each; (f) reports older than expiry + walk + window are never read (the bounded read of R3, checked through the history filter the calculator asks for); (g) Picard (center-only) never has a sleeping row, even with reports from two worktrees; (h) a single worktree: unchanged from today (the existing scenarios stay as they are). Stub first: the rows the calculator gives today; run red because the sleeper rows are missing.
- [x] T037 [US7] GREEN (D2): in `PresenceRules.ReadStart` add the sleeper window; in `PresenceCalculator.Snapshot` keep the sleeping rows of an agent that has an awake or walking row (the `awake` filter in the current code drops them), and label them as `Labeled` does. **Built tests that change**: any store scenario that has a sleeping worktree beside an awake one and expects only the awake row (the run names them).
- [x] T038 [US7] Deliberate-break pins for T037, one at a time: (1) drop the sibling condition (always keep the rows): scenario (c) fails; (2) make the window check `<=`: scenario (b) fails at the boundary; (3) keep rows for Picard: scenario (g) fails; (4) read only expiry + walk: scenario (b) fails. Record the failing test name of each in the commit and revert.
- [x] T039 [US7] RED: scene tests in `tests/MarsTown.Scene.Tests/Scenarios/Presence/SleepingInHouseTests.cs` on `SceneBuilder.Build` with colony views (US7 scenarios 1 to 10): (a) a sleeping row: no `agent_lying` part lies on the house spot (the tile in front), a lying figure's feet are inside the house's eaves diamond, the house object has a `cutaway` polygon and a `house_floor` polygon and no `roof` polygon, a `state_tag` text `zZZ` is above the house's eaves; (b) no sleeper: the house has four `roof` polygons, no `cutaway`, no `zZZ`; (c) a walking row (any fraction, including 1.0) and a working row: outside, house roof on; (d) the same agent as a walking row then a sleeping row with the same time stamps: roof off exactly at the sleeping row (US7.3, FR-019) and a new walk out puts the figure on the house spot with the roof on (US7.4); (e) two sleeping rows of one agent: one figure inside the eaves diamond, the tag `zZZ`, one house open; (f) several sleeping rows: the drawn figure is the first in path order, a row with no path first; (g) Picard's row at the colony center (and a missing colony center): his house has its roof, no figure of his is inside; (h) an agent awake at its house with a note (place not on the map): standing in front of the house, roof on; (i) an unreadable house with a sleeping row of its (impossible) agent: still dashed and not opened; (j) a stale colony with a sleeper: `stale_mark` and the stale tag are present beside the `cutaway`, and the sleeper's object is later in the draw list than the house (drawn over); (k) Watney (no house) and an agent with no house: nothing is drawn inside; (l) an agent with no presence rows is drawn as today (D3, standing at the house); (m) two houses, one occupied: only that one is open; (n) the object ids, ranks and `ToJson` of scenes with no sleeper are identical to the pins (nothing else moves). Add the `sleepers` parameter to `AgentDrawing.Houses` first, ignored, and the stub `Sleepers` returning none, so the tests compile and run red on behavior (the figure is still in front, the roof still on).
- [x] T040 [US7] GREEN: implement R11 and R12's drawing: `PresenceDrawing.Sleepers` (houses with sleeping rows, the drawn row by path order), `PresenceDrawing.Sleeping` (one figure inside the eaves diamond, `agent_lying`, `agent_head`, `agent_initial`, `agent_shadow`, the tag `state_tag` `zZZ` above the opening), `AgentDrawing.House` (the open roof: `cutaway` outline, `house_floor`, none of the four `roof` polygons; walls, door, label and stale mark stay; unreadable houses ignore it), and the wiring in `SceneBuilder`. Part names as the data model lists them. Run `py tools/complexity.py src/MarsTown.Scene` and keep `PresenceFigure` simple (split a method rather than raise its complexity).
- [x] T041 [US7] RED then GREEN: hover in `tests/MarsTown.Scene.Tests/Scenarios/Presence/SleepingHoverTests.cs` on `Hover.At`: the mouse on a house with a sleeper reads `Hodor · asleep`; on a sleeper with a worktree `Hodor · fix-parser · C:/work/a`; on an empty house `Hodor`; on a sleeper with no worktree `Hodor · asleep`; a sleeper hits before the house (topmost); the farm figure text and the building, alien and office texts are unchanged; nowhere else returns text (hover-only). The tests run red because a sleeper is not a hit-tested figure and the house text is the bare name; then generalise `Hover.FarmFigure` to any figure with a worktree path and add the house text. **Built tests that change**: none expected in `HoverTests` (a house still reads the agent name when empty).
- [x] T042 [US7] **Built tests that change** (on purpose, in the commit of T040; the plan lists them): replace `PresenceSceneTests.A_sleeping_agent_lies_in_front_of_its_house_with_zZZ_above_it`; give `AlienFloydTests.HouseFeet` the house spot from `MapPlaces.HouseSpot`; assert the sleeper is inside the house in `WorkplaceFigureTests` T026, T028 and T053; move the crop in `WorkplaceGoldenTests.Sc004_...`; run `WorkplaceNotByColorTests` and the four-states tag test unchanged.
- [x] T043 [US7] RED then GREEN: the sleeping state differs from a closed house and from a walking figure without color (FR-021): in `tests/MarsTown.Scene.Tests/WorkplaceNotByColorTests.cs` style, grayscale crops of the house (roof on, sleeper inside) differ; the tag text `zZZ` is present as text. Then update `Pins/scene-pins.txt` for the lines the plan names (copy from the path the pin test prints, after reading the diff to be sure only `agent` and `house` lines of the scenes with sleepers changed), and add pinned scenes `sleepers-1` and `sleepers-3` (three sleeping rows, one figure) (as new lines, to `SceneOutputPinTests.Scenes`).
- [x] T044 [US7] Deliberate-break pins for T040, one at a time, each seen red in the named test and reverted: (1) draw the lying figure on the house spot again: T039(a) fails; (2) always draw the four roof triangles: T039(a) and (e) fail; (3) open the roof for a walking row: T039(c) fails; (4) open the roof for Picard's house: T039(g) fails; (5) draw every sleeping row: T039(e) fails; (6) draw the sleeper before the house: T039(j) fails; (7) open an unreadable house: T039(i) fails. Record the test names in the commit.
- [x] T045 [US7] Golden candidates (after T033): add `tests/MarsTown.Game.Tests/SleepingGoldenTests.cs` with three skipped tests, rendered through `SceneImage` from colony views as in `WorkplaceGoldenTests`: `sleeping-one`, `sleeping-arrival-walking`, `sleeping-arrival-inside`; write the images to `Golden/candidates/` only; regenerate the candidates `presence.png`, `workplaces-idle.png`, `workplaces-fallback.png` and `workplaces-findings.png` the same way. No file in `Golden/` (approved) is edited: `git diff --stat -- tests/MarsTown.Game.Tests/Golden` lists only `Golden/candidates/`; the active golden tests (`alien-*`, `empty`, `desk-*`) pass unchanged.
- [ ] T046 [US7] Developer approval of each new and regenerated candidate (T045); then move each approved one to `Golden/` and remove the skip from its test. Blocks nothing else.
- [x] T047 [US7] Docs: `docs/style-guide/agents.md` (asleep is inside, the roof cut away, one figure per house, hover texts; the image `sleeping.png`; the approved date once approved), `docs/mockups/README.md` (the approval line), regenerate the HTML mirror with `dotnet run --project src/MarsTown.Docs.Cli -- generate`; the quickstart step is in place.
- [ ] T048 [US7] Walk it in the game window: `marstown-game` on a fixture repo: one Hodor asleep (inside, roof open), a report puts him at a building (roof back on the house, the building opens), `done` (he walks to the door, then inside), two worktrees of Hodor with one working (D2), the house hover text. Note the result in the History line.
- [x] T049 [US7] Run `tools/check.ps1`, `tools/tdd_check.ps1` (every `feat:` commit has a `Red:` line) and `py tools/complexity.py src/MarsTown.Presence src/MarsTown.Scene`; confirm every US7 scenario ran as a scene test or scenario test (SC-007); update the spec Status and History and the `specs/README.md` row.

### Which built tests and goldens change (US7)

See [plan.md](plan.md), "Built tests that change" and "Golden images": tests `PresenceSceneTests` (one), `AlienFloydTests` (helper), `WorkplaceFigureTests` (three), `WorkplaceGoldenTests` (one crop), possibly store scenarios (D2) and `scene-pins.txt` (named lines); no approved golden image is edited; candidates regenerated: `presence`, `workplaces-idle`, `workplaces-fallback`, `workplaces-findings`; new candidates: `sleeping-one`, `sleeping-arrival-walking`, `sleeping-arrival-inside`.

## Dependencies

- Phase 1, then Phase 2, then US1 (all later stories reuse the calculator), then US2; US3, US4, US5 follow US1 and are independent of each other; US6 table (T024, T025) is independent after Phase 1; T016, T026, T027 wait for 004 and the mockup; T028 waits for 003.
- Within a story: RED task, see it fail, GREEN task.
- Phase 10 (US7): T034 to T038 (data) need D2 and no mockup; T033 gates T039 to T049; T039 before T040, T041 after T040, T042 with T040, T043 and T044 after T040, T045 after T043, T046 and T048 last, T049 after everything. T040 changes the draw list the 004 and 009 pins describe, so run the whole scene suite after it.

## Parallel examples

- T004 and T007 can be written together (different files, after T003); T006 can run any time after T001; after US1, the US3, US4, US5 RED tasks can be written together (different files), then made green one at a time in `PresenceCalculator.cs`.

## Implementation strategy

MVP is Phase 1, 2, US1 and US2 (headless presence and expiry, no UI). Then US3 to US5, then US6 table. UI placeholders come after the mockup is approved.

- [x] T054 (Done 2026-12-21: no edit needed; on 3910a6f `PresenceSceneTests`, `SleepingInHouseTests`, `WorkplaceFigureTests` and `AgentSpotTests` pass, 75 tests, their tiles from `Layout` or literals already at the new layout, for example the audit office spot (5, 3); the `*.firstrow.png` renders of `presence` and `sleeping-*` were made and promoted in 891c92c and `PresenceGoldenTests`, `SleepingGoldenTests`, `SpotGoldenTests` run unskipped and pass, 9 tests.) **Waits for 004 T081** (the layout constants change there, once). After it is merged: run the presence and sleeping scene tests (`PresenceSceneTests`, `SleepingInHouseTests`, `WorkplaceFigureTests` walk and standing-spot tests) and confirm they pass, all computing from `Layout`; a literal pixel that fails is a test pin to refresh and is named in the commit. The walk to the colony center and to the offices now ends at (0, 2) (Picard inside once 004 T060 is built), (4, 2) and (8, 2). Images: `presence` and `sleeping-one`, `sleeping-arrival-walking`, `sleeping-arrival-inside` (buildings and the farm move) are re-rendered by 004 T082's procedure as `*.firstrow.png` candidates; no approved image is edited. No constant is changed here.

## Phase 11: US7 amendment, no sleepers beside an awake sibling (developer, 2026-12-16)

Developer: "if at least one Hodor is awake, no Hodors should be sleeping." Withdraws the 60-minute sleeper rows of D2 (T034 to T038 stay as history; the code they built is changed here). Data only, the map is unchanged.

- [x] T055 [US7] RED: in `tests/MarsTown.Store.Tests/Scenarios/Presence/SleeperScenarios.cs` rewrite the scenarios of T036 to the new rule, with a stub that still keeps the sleeping rows so they fail on behavior: (a) Hodor in W1 and W2, W1 `done` at T and W2 working: at T+walk and at any later time while W2 is awake W1 has no row, W2 has its working row, and Hodor has no sleeping row; (b) W2 waiting for a decision, or walking to a place, also gives W1 no row; (c) W1 and W2 both `done`: after the later walk's end Hodor has exactly one unlabelled sleeping row at the house, `since` the later walk end; (d) a silent worktree (expiry) beside an awake sibling has no row after expiry + walk; (e) three worktrees, one awake: only the awake row; (f) reports older than expiry + walk are never read (the read window is expiry + walk, checked through the history filter); (g) Picard (center-only) never has a sleeping row; (h) a single worktree: unchanged. Run red because the sleeping row of W1 is still kept.
- [x] T056 [US7] RED then GREEN: the walk-home-to-no-row case in the same file: Hodor W1 sends `done` while W2 works; just after T the row of W1 is `walking` with a walk home (reason done) and W2 works; at T+walk-1 second W1 is still walking; at T+walk W1 has no row (not a sleeping row), so no figure is inside the house. GREEN: in `PresenceCalculator.Snapshot` return only the non-sleeping rows when the agent has one, remove `WentHomeWithin` and the `sleepWindow` local. Run T055 and T056 green.
- [x] T057 [US7] RED then GREEN: remove the sleeper window. RED: in `PresenceSettingsTests.cs` delete the `sleep_minutes` tests (absent gives 60, 15, non-numeric) and add one that a `sleep_minutes` row in `settings` has no effect on the read window (`PresenceRules.ReadStart` equals now minus twice the expiry minus the walk), which fails while the window is read. GREEN: remove `DefaultSleepMinutes`, `SleepMinutes`, `Sleep` and the `sleep_minutes` key from `PresenceSettings.cs`, and `- settings.Sleep` from `PresenceRules.ReadStart`; remove the `Sleep` use in `PresenceCalculator.Snapshot`.
- [x] T058 [US7] Deliberate-break pins for T056 and T057, one at a time, each seen red in the named test and reverted: (1) keep the sleeping rows beside an awake sibling again (the old `WentHomeWithin` rule): T055(a) fails; (2) drop the walking row of W1 at once on `done`: T056 fails at T+walk-1; (3) return no sleeping row when all are home: T055(c) fails; (4) read the old longer window: T057 fails. Record the failing test name of each in the commit.
- [x] T059 [US7] Fix the fallout and verify: run the Presence, Store and Scene suites and name every other test that expected a sleeping row beside an awake sibling (the plan lists `SleeperScenarios` and `PresenceSettingsTests`; the run names the rest, for example scene fixtures); edit those on purpose in the commit of T056. Run `tools/check.ps1`, `tools/tdd_check.ps1` (every `feat:` commit has a `Red:` line) and `py tools/complexity.py src/MarsTown.Presence`; confirm the US7 scenario 5 ran as a store scenario (SC-007). No golden image changes (none shows a sleeper beside an awake sibling).

Order: T055, T056 (red then green), T057, T058 after T056 and T057, T059 last.

## Phase 12: smoother walking and a spot for every agent (US8, US9; amendment 2026-12-18)

Depends on 004 T095 (turned ground points) and T090 (buildings per line).

- [x] T060 [US9] Red: `tests/MarsTown.Scene.Tests/Scenarios/Presence/AgentSpotTests.cs`: for 1 to 12 rows (mixed agents and worktrees) at a building, office, data core, colony center, farm, alien site and in front of a house: all spots differ, lie inside the place, are stable across builds and turn with all 8 views; one agent keeps today's point; sleepers in houses unchanged.
- [x] T061 [US9] Implement the spot function in `MapPlaces.cs` and use it in `PresenceDrawing`, `WorkplaceDrawing`, `ColonyCenterDrawing` and `AlienDrawing`; green; name any built test that changes.
- [x] T062 [US8] Red: tests (Scene, and `MapSessionTests`) that a walking figure's position follows the clock between refreshes, ends on its spot, and is the same for the same time.
- [x] T063 [US8] Implement the draw time in `MapSession` and `SceneBuilder`; green.
- [x] T064 [US8] Red then green: the 4 frame walk cycle in `PresenceDrawing`, and its row in the animation table (FR-007); the grayscale difference between states still holds.
- [x] T065 Update the agent page of `docs/style-guide/` (spots, walk cycle) and regenerate the HTML mirror.
- [x] T066 Render candidates (several agents at one building and office; the walk frames), tests skipped by name; never edit an approved image; run `tools/check.ps1`, `tools/tdd_check.ps1`, `py tools/complexity.py src/MarsTown.Scene`.
- [ ] T067 STOP, owed to the developer: watch a walk and a crowded building in the window; accept US8 and US9.
