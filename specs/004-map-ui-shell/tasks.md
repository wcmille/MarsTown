---

description: "Task list for Map, UI Shell and Watney's Data Core (feature 004)"
---

# Tasks: Map, UI Shell and Watney's Data Core

**Input**: Design documents from `specs/004-map-ui-shell/` (plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md)

**Tests**: REQUIRED (constitution III, FR-014). Every code task is preceded by the test task that covers it, then a "run, see red for the right reason" step. Run scene tests with `pwsh tools/check.ps1 -Only MarsTown.Scene.Tests` and golden tests with `-Only MarsTown.Game.Tests`.

**Mockup gate**: tasks marked **[MOCKUP]** build new drawings and wait for a developer-approved mockup whose building heights equal task counts (FR-003); the current mockup is approved only "as a start" (Picard note 4). Do not start a [MOCKUP] task until Picard records the approval. Tasks without the marker do not draw.

**Organization**: Setup, Foundational, then user stories in spec priority order.

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Setup (headless render proof first)

- [x] T001 Write the failing spike test in a new `tests/MarsTown.Game.Tests` (xUnit, net10.0, references `src/MarsTown.Game`): render one known triangle and one text rectangle to a 256 x 128 PNG twice with MonoGame DesktopGL on a hidden window and assert the two byte arrays are identical and the pixel at a known point is the triangle color (research R1, FR-014). Create the empty `src/MarsTown.Game` project (`MonoGame.Framework.DesktopGL` 3.8.6.1 with `MonoGame.Library.SDL` and `MonoGame.Library.OpenAL`, restored from the local cache only) and add both to `MarsTown.sln`.
- [x] T002 Run T001; confirm it fails because no renderer exists (not a build error).
- [x] T003 Implement the smallest `src/MarsTown.Game/PngWriter.cs` and hidden-window render-target helper so T001 is green. If no hidden window or software path gives a context, record that in research.md R1 (proposal P1: own rasterizer in `src/MarsTown.Scene`) and stop for Picard. Record whether exact byte comparison is stable (research R6, proposal P5).
- [x] T004 [P] Create `src/MarsTown.Scene` (library, no MonoGame) and `tests/MarsTown.Scene.Tests` (xUnit; fixtures folder `Fixtures/`), add to `MarsTown.sln`; confirm `pwsh tools/check.ps1 -Only MarsTown.Scene.Tests` builds clean.

## Phase 2: Foundational (primitives, reader, layout)

- [x] T005 Write failing tests: `ColonyReader` reads the JSON in `contracts/colony-input.md` into `ColonyView`; missing fields, no `features`, empty object and invalid JSON give an empty view with no exception (FR-008); unknown fields are ignored. Files `tests/MarsTown.Scene.Tests/ColonyReaderTests.cs` and `Fixtures/*.json` (colony-input.md).
- [x] T006 Run T005; confirm red.
- [x] T007 Implement `src/MarsTown.Scene/ColonyReader.cs` and `Primitives.cs` (types in data-model.md Scene); T005 green.
- [x] T008 Write failing tests for `Layout`: tile 64 x 32 projection, data core at tile (0,0), buildings in colony order 4 per row, houses in a row, with the constants from data-model.md Geometry; same input gives same points; two objects with the same label get " (2)", " (3)" suffixes; a long label is shortened with an ellipsis and keeps its full name (research R8, spec Edge Cases). `tests/MarsTown.Scene.Tests/LayoutTests.cs`.
- [x] T009 Run T008; confirm red.
- [x] T010 Implement `src/MarsTown.Scene/Layout.cs`; T008 green.
- [x] T011 Write failing tests for `BitmapFont`: every character used by the ticker templates and labels has a glyph; text is emitted as rectangles at an integer scale; an unknown character draws a box (research R3). `tests/MarsTown.Scene.Tests/BitmapFontTests.cs`.
- [x] T012 Run T011; confirm red, then implement `src/MarsTown.Scene/BitmapFont.cs`; green.

## Phase 3: User Story 1 - See the colony of my project (P1)

**Goal**: labeled buildings, houses, data core from the colony JSON; repeatable rendering.

**Independent Test**: three-specs and agents fixtures give the expected primitives; two builds are equal.

- [x] T013 [US1] Write failing scenario tests in `tests/MarsTown.Scene.Tests/Scenarios/Us1ColonyTests.cs`: sc.1 three features and no tasks give three labeled buildings at placeholder height plus the data core; sc.2 agents Hodor, Floyd and Carol give three labeled houses and none for Watney (a Watney entry with `house:true` is ignored); sc.3 building the scene twice from the same JSON gives equal primitive lists and equal serialization (FR-001, FR-002, FR-005, FR-006, FR-014).
- [x] T014 [US1] Run T013; confirm red.
- [x] T015 [US1] **[MOCKUP]** Implement `src/MarsTown.Scene/SceneBuilder.cs` (buildings with label, houses, data core, painter's order) per data-model.md Geometry constants; T013 green.
- [x] T016 [US1] Write the failing golden test (add a project reference from `MarsTown.Game.Tests` to `MarsTown.Scene`) `tests/MarsTown.Game.Tests/GoldenTests.cs` for the three-specs fixture and the repeated-render identity check (SC-001); run red (no `PrimitiveRenderer`).
- [x] T017 [US1] **[MOCKUP]** Implement `src/MarsTown.Game/PrimitiveRenderer.cs` (draw a `Scene` to a render target) and the `--render <colony.json> [--events] <out.png>` command in `src/MarsTown.Game/Program.cs` (contracts/game-command.md); the developer approves the PNG and it is stored in `tests/MarsTown.Game.Tests/Golden/`; T016 green.

## Phase 4: User Story 2 - Read progress at a glance (P1)

**Goal**: floors, outline, faint floor lines, progress bar and true count label.

- [x] T018 [US2] Write failing tests in `tests/MarsTown.Scene.Tests/Scenarios/Us2ProgressTests.cs`: sc.1 10 tasks with 4 done gives 4 solid floors, 6 outline floors and bar text "40%"; sc.2 no tasks gives placeholder height and an empty bar; sc.3 all done gives a full bar and no outline; sc.4 40 tasks with 10 done gives 30 floors, label "40 tasks" and "25%"; a test that the bar uses `progress` from the JSON even when it disagrees with the counts (FR-003, FR-004; floors rule and `Scene` size in data-model.md Geometry).
- [x] T019 [US2] Run T018; confirm red.
- [x] T020 [US2] **[MOCKUP]** Extend `src/MarsTown.Scene/SceneBuilder.cs` with solid and outline floors, faint floor lines and the progress bar; T018 green.
- [x] T021 [US2] Write the failing golden test for a feature at 0, some and all tasks done and the 40-task case, run red, then store approved goldens; green.

## Phase 5: User Story 3 - See where an agent is working (P2)

- [x] T022 [US3] Write failing tests in `tests/MarsTown.Scene.Tests/Scenarios/Us3CutawayTests.cs`: sc.1 Hodor at feature 004 gives a cutaway primitive on that building with an agent shape inside and roofs on the others; sc.2 no agent at a building gives every roof and each agent at its house; an agent at a place type other than a feature site stays at its house (colony-input.md rules) (FR-007).
- [x] T023 [US3] Run T022; confirm red.
- [x] T024 [US3] **[MOCKUP]** Implement the roof, the cutaway placeholder and the agent shape in `src/MarsTown.Scene/SceneBuilder.cs`; T022 green; add and approve the golden image.

## Phase 6: User Story 4 - Missing and stale data are not errors (P2)

- [x] T025 [US4] Write failing tests in `tests/MarsTown.Scene.Tests/Scenarios/Us4MissingStaleTests.cs`: sc.1 a view with no features and no agents gives only the data core and a banner "The colony is empty"; sc.2 a stale feature or the agents section (003's `status_synced` false, `store-missing` or `store-unreadable` warnings, see contracts/colony-input.md) gets a hatch polygon and the text "STALE" (not color alone, FR-016); sc.3 `FolderCheck` returns the plain message for a folder without `specs/` and creates and changes nothing (check the folder listing before and after) (FR-008, FR-009); an unreadable agent draws the dashed "?" house and its warning reaches the ticker.
- [x] T026 [US4] Run T025; confirm red.
- [x] T027 [US4] Implement `src/MarsTown.Scene/FolderCheck.cs`; **[MOCKUP]** implement the empty banner, stale mark and unreadable house in `SceneBuilder.cs`; T025 green; goldens for empty and stale scenes approved.

## Phase 7: User Story 5 - Follow events in the ticker (P2)

- [x] T028 [US5] Write failing tests in `tests/MarsTown.Scene.Tests/Scenarios/Us5TickerTests.cs` from event fixtures: sc.1 "Hodor reports starting feature 004" gives a line naming Hodor and 004; sc.2 a refusal event (a `decision` row with `detail.refused` true) gives "Watney declined: {action}, asked by {who}"; sc.3 a commander event shows source commander; sc.4 a Watney narration is shown in place of the template line, or as its own line when it references no event (research R5); one test per template kind; `TickerLine.Source` and `TickerLine.FromWatney` as defined in data-model.md; a narration with no `detail.replaces_event_id` is its own line (and one with it replaces that event's line once 002's template v2 exists; test both, the second against a fixture row); last 50 lines, oldest first; text from the database is never interpreted (FR-010, FR-011; data-model.md TickerLine).
- [x] T029 [US5] Run T028; confirm red.
- [x] T030 [US5] Implement `src/MarsTown.Scene/Ticker.cs`; T028 green.
- [x] T031 [US5] **[MOCKUP]** Draw the ticker strip at the bottom of the scene in `SceneBuilder.cs` with a failing-first test for its primitives (source word drawn as text, so source is not color alone) and an approved golden.

## Phase 8: User Story 6 - Approve the look with the sample sheet (P3)

- [x] T032 [US6] Write failing tests in `tests/MarsTown.Scene.Tests/Scenarios/Us6SampleSheetTests.cs`: sc.1 the sheet contains one labeled drawing for each kind in 003's registry (`ObjectKinds`) that is in this feature's list (data-model.md Map object kinds); sc.2 a kind with no drawing and not in the later-features allow-list fails the test naming the kind, and is drawn as a plain gray box with its kind name; the sheet is deterministic (FR-012, SC-004).
- [x] T033 [US6] Run T032; confirm red.
- [x] T034 [US6] **[MOCKUP]** Implement `src/MarsTown.Scene/SampleSheet.cs` (feature building at each stage this feature has, house, data core, agent, progress bar, stale mark, cutaway) and `--render-sheet <out.png>` in `src/MarsTown.Game/Program.cs`; T032 green.
- [x] T035 [US6] Write the failing golden test `sample-sheet.png` (sc.3: fails when a drawing changes until a new image is approved), run red against no stored image; the developer approves the sheet against the mockup and the image is stored; green. This is the one manual step (SC-005).

## Phase 9: Shell and moved-to-plan items

- [x] T036 Write failing tests for `Camera` (arrow-key offset, wheel zoom clamped to 0.5 to 2, same camera gives same screen points) and `Hover` (a point inside a shortened label's object returns the full name) in `tests/MarsTown.Scene.Tests/CameraHoverTests.cs` (research R7).
- [x] T037 Run T036; confirm red, then implement `src/MarsTown.Scene/Camera.cs` and `Hover.cs`; green.
- [x] T038 **[MOCKUP]** Implement the window loop in `src/MarsTown.Game/Program.cs`: `marstown-game <folder>`, folder check, rebuild the scene from the latest colony JSON every 2 seconds and on focus (no private state), arrow-key and wheel camera, hover tooltip; read-only (FR-015). Test first: a unit test that no code path in `MarsTown.Game` or `MarsTown.Scene` references git, process start of git, or file writes except the `--render` output (a reflection or source scan test), run red against a deliberately added call, then green.

## Phase 10: Integration with the real model

- [x] T039 `contracts/colony-input.md` was reconciled with feature 003's colony JSON contract in the 2026-12-16 reconciliation. Update every fixture and test written from the first-draft names (`kinds`, `no_tasks`, `readable`, `stale`, `stale_sections`, string `number`, `place.type` `feature_construction_site`) to the new names (red first, then green), and re-check the contract against 003's real output once 003 is built.
- [x] T040 When 003 is built: write failing end-to-end scenarios using the 002 `FixtureRepo` harness for US1 sc.4 (the MarsTown repo's own specs appear as buildings) and US4 sc.1 (specs folder, no database), run red, wire the 003 model library into `MarsTown.Game` in place of fixture JSON; green.

## Phase 11: Polish

- [x] T041 [P] Add a failing-first test that no asset files are used (FR-013): the game and scene projects contain no content, font, image or audio files and no `Content.Load` calls. Then run the whole fast suite and `dotnet format --verify-no-changes`; check every acceptance scenario in spec.md has a test (SC-005) and every state that differs by color also differs by shape or text (SC-006) with one test that scans primitives for fill-only distinctions.
- [x] T042 [P] Run `quickstart.md` end to end; list owed slow tests (golden tests if they exceed the fast-test budget).

## Dependencies

- T001 to T003 first (render proof); T004 independent of them.
- Phase 2 before all stories. US1 before US2 to US5 (they extend `SceneBuilder`). US6 needs the drawings of US1 to US4. Phase 9 needs US1. Phase 10 needs feature 003.
- [MOCKUP] tasks wait for the approved mockup.

## Parallel opportunities

T004 beside T001 to T003. In Phase 2, T005, T008 and T011 write different test files. US5 (ticker logic T028 to T030) does not depend on drawing and can run beside US2 to US4 logic. T041 and T042.

## Implementation strategy

MVP is Phases 1 to 3 (render proof, foundation, US1): buildings, houses and data core on screen. Then US2 (progress), US3, US4, US5, US6 (sample sheet approval), then the shell and the real model.
- [x] T043 [US1] Tentative floors (developer decision, 2026-12-16; needs 003 T055): when a feature has `tasks_tentative_done` above `tasks_done`, the building draws the extra floors as tentative: a dashed outline, no fill, so it never depends on color alone (SC-006); the label shows `done/total` with the tentative count in brackets. Merged tasks stay solid. Failing tests first in `tests/MarsTown.Scene.Tests`, a new golden candidate (not approved until the developer approves it). Update `contracts/colony-input.md`.
