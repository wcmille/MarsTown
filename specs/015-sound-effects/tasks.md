---

description: "Tasks for Sound effects (feature 015)"
---

# Tasks: Sound effects

Planned by the developer 2026-12-21 ("Build it"; D1 to D8 as recommended). Design: [plan.md](plan.md). Every code task is Red-Green: write the test, run it, see it fail for the right reason, then make it pass. All tests are headless: no audio device, no real clock, no sleeps (FR-012, SC-007).

## Phase 1: Setup

- [x] T001 Create `src/MarsTown.Sound` (references `MarsTown.Scene`) and `tests/MarsTown.Sound.Tests`, add both to `MarsTown.sln`; no product code.

## Phase 2: Table and event sources (US1, FR-001, FR-002, FR-014)

- [x] T002 Failing tests, then `SoundKind` and `SoundTable.Default` in `src/MarsTown.Sound/SoundTable.cs`: 13 rows in the spec's order, one per kind, each with a character and a recipe; rows 1 to 9 enabled and 10 to 13 disabled (D1).
- [x] T003 Failing tests, then `SoundEvents.Read` in `src/MarsTown.Sound/SoundEvents.cs`: history rows to `SoundEvent(Id, Kind)` per plan.md (started, bug_found, decision_request, test_result red and green, progress `new_day_ok`, spec_status Planned, refused decision); other kinds and bad JSON give none.
- [x] T004 Failing tests, then `SoundFacts.From(ColonyView)` and `SoundFacts.Changes(before, after)` in `src/MarsTown.Sound/SoundFacts.cs`: a done count up (merged or tentative), a status that became Done, an alien that became dead, a feature that appeared or left; no facts for an empty or refused colony.

## Phase 3: Decider (US1, US2, FR-003 to FR-005, FR-011)

- [x] T005 Failing tests, then `SoundDecider` in `src/MarsTown.Sound/SoundDecider.cs`: opening over 50 past events requests none, then one new event requests one; the same event never sounds twice (US2 sc.1 and 2, SC-002, US1 sc.1, 3, 4).
- [x] T006 Failing tests, then the limits: one per kind per frame, at most 3, at least 250 ms per kind with an injected time, disabled kinds silent, 20 events give at most 3 and nothing is queued for later frames (US1 sc.2, US2 sc.3, SC-003, D3).
- [x] T007 Failing tests, then the silent cases: a replay frame (time-lapse), facts that return after a missing or stale state, a refresh with the same ids, an unreadable store, and `Reset()` on a project switch (FR-011, edge cases).
- [x] T008 Failing tests that agent-written text never reaches the sound code: a row whose message names another kind sounds only by its own kind, and `SoundEvent` has no string member (edge case).

## Phase 4: Sound bank (FR-006, FR-007, FR-012, FR-013, D2, D8)

- [x] T009 Failing tests, then `SoundBank` in `src/MarsTown.Sound/SoundBank.cs`: for every row, mono 16-bit 22050 Hz PCM that is not silent, peaks under 60 percent of full scale, starts and ends at 0, is at most 0.5 s (sol rollover at most 1.5 s, at least 0.5 s), differs from every other kind and is the same on every call; green rises and red falls (pitch direction); bytes are little-endian.

## Phase 5: Port, player and settings (US3, US4, FR-008, FR-010)

- [x] T010 Failing tests, then `IAudioPort` and `SoundPlayer` in `src/MarsTown.Sound/SoundPlayer.cs`: a recording fake gets each kind at the volume (40 percent is 0.4); muted or volume 0 sends nothing and opens no port; a port that throws on opening or on play gives exactly one note "Sound is unavailable." and no later calls (US3 sc.1, 2, US4, SC-005, SC-006).
- [x] T011 Failing tests, then `SoundSettings` and `SoundSettingsFile` in `src/MarsTown.Sound/SoundSettings.cs`: muted at 50 percent by default (D4); toggle; wheel steps of 10 held to 0 to 100; a round trip through a temporary folder; a missing or bad file reads as the default without throwing; the folder is created; nothing is written outside it (US3 sc.3, D7).

## Phase 6: The control (FR-009, D5)

- [x] T012 Mockup board `docs/mockups/2026-12-21/Sound.html` of the control (off, on at three volumes, hover, a long ticker line cut before it, the 640 by 480 window), in the style guide's look; built against under the optimistic image policy (docs/Orchestration_Notes_Picard.md item 9).
- [x] T013 Failing tests, then `SoundControl` in `src/MarsTown.Scene/SoundControl.cs` and `SceneOptions.Sound`: the box at the right end of the ticker strip, inside the window at every size; "Sound off" with a cross, "Sound on" with one to three arcs by volume, "Volume N%"; hover adds a second border and the tooltip; the ticker text is cut before the box; without `SceneOptions.Sound` the scene is unchanged.
- [x] T014 Golden candidates `sound-off`, `sound-on` and `sound-hover` in `tests/MarsTown.Game.Tests/Golden/candidates/`, their tests skipped by name; Picard promotes them.

## Phase 7: Game wiring (US1 to US4)

- [x] T015 Failing tests, then `GameSound` in `src/MarsTown.Game/GameSound.cs` and `MapSession.Reads`, `LastEvents`, `Sound`: opening a folder is silent, a new event then sounds once when unmuted; muted sounds nothing and unmuting does not replay; `M` toggles and the file keeps it; a click on the control toggles and is taken, a click elsewhere is not; the wheel over the control steps the volume and is taken; nothing while the project dialog or the beacon panel is open; a new session (project switch) is silent for its history; a throwing port adds one ticker note; the control's state is drawn on the session.
- [x] T016 `MonoGameAudio` (the device adapter, no logic, no test) and `MapWindow` wiring: `GameSound.Update` each frame, key `M`, click and wheel routed through `GameSound` first.

## Phase 8: Documents and checks

- [ ] T017 `docs/style-guide/sound.md` (the control and the sound characters), a link from `docs/style-guide/index.md`, the HTML mirror regenerated.
- [ ] T018 `tools/check.ps1`, `tools/tdd_check.ps1`, the slow tests of each changed project; the sound test set's time is under 2 seconds (SC-007).
Owed by the developer, not tasks: hearing each enabled sound in the real window and judging it pleasant, looking at the mockup and the candidates, and accepting the feature.
