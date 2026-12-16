---

description: "Task list for Building Visuals (feature 012)"
---

# Tasks: Building Visuals

**Input**: Design documents from `specs/012-building-visuals/` (plan.md, spec.md, research.md, data-model.md, contracts/visuals-api.md, quickstart.md)

**Tests**: REQUIRED (constitution III). Every code task is preceded by the test task that covers it, then a "run, see red for the right reason" step. A stub that compiles and returns a wrong value comes first, so red is an assertion failure and never "type missing". Run with `powershell -NoProfile -File tools/check.ps1 -Only MarsTown.Visuals.Tests`. Commits carry `Red:` lines.

**Organization**: By user story in the plan's Red-Green order (US2, US1, US3, US4, US5), then reader, golden images and integration.

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Setup

- [ ] T001 Add `src/MarsTown.Visuals/MarsTown.Visuals.csproj` (library, net10.0, no package references) and `tests/MarsTown.Visuals.Tests/MarsTown.Visuals.Tests.csproj` (xUnit, same cached package versions as `tests/MarsTown.Store.Tests`, reference to the library) to `MarsTown.sln` (plan, Technical Context).
- [ ] T002 Add compiling stubs with wrong values: `BuildingInput`, `BuildingView`, `BuildingViewFactory.Create`, `DisplayList` (with `Polygon`, `Line`, `Text`, `SpriteOp` and fill and line styles, research R3), `BuildingPainter.Paint` in `src/MarsTown.Visuals/` per data-model.md and contracts/visuals-api.md.
- [ ] T003 Confirm `tools/check.ps1 -Only MarsTown.Visuals.Tests` builds clean (warnings as errors, format) on the stubs.

## Phase 2: Foundational (test helpers)

- [ ] T004 Write the failing test helper smoke test: a `BuildingInputBuilder` (fluent: stage, status, total, done, progress, agent) and a `DisplayListQuery` (count polygons by fill, lines by style, find text) in `tests/MarsTown.Visuals.Tests/Painting/` and `Views/`, with a test that the builder makes a valid input.
- [ ] T005 Run T004; confirm red for the right reason (assertion on a wrong stub value). Implement the helpers; green.

## Phase 3: User Story 2 - Height shows the number of tasks (P1)

**Goal**: floors, solid, wire, placeholder, cap, label, floor lines (FR-002, FR-003, FR-004, FR-013).

**Independent Test**: fixtures of 0, 5 of 10, 10 of 10, 30 and 40 tasks.

- [ ] T006 [US2] Write failing tests for US2 sc.1 to sc.7 and SC-002, SC-003 in `tests/MarsTown.Visuals.Tests/Views/HeightTests.cs`: 0 tasks gives placeholder height and no floor lines; 10 tasks 4 done gives 4 solid, 6 wire, 10 floor lines; one more done gives 5 and 5; more tasks is taller up to 30; 40 tasks 12 done gives 30 floors, 9 solid, 21 wire (30 x 12 / 40), label `... - 40 tasks`; exactly 30 tasks gives 30 floors; 40 tasks 35 done gives 26 solid and 4 wire; 40 of 40 gives 30 solid, 0 wire and the flag; 1 of 40 gives 1 solid; 39 of 40 gives 29 solid; 30 tasks 12 done gives 12 solid; zero-task tasks file as no tasks; done above total is clamped (BuildingInput.TasksDone in data-model.md; data-model.md BuildingView.FloorsDrawn, BuildingView.HeightFloors, BuildingView.SolidFloors, BuildingView.WireFloors, BuildingView.FloorLines, BuildingView.Label ).
- [ ] T007 [US2] Write failing painting tests in `tests/MarsTown.Visuals.Tests/Painting/FloorPaintingTests.cs`: drawn floor primitives equal solid plus wire floors, no floor primitive beyond 30, one faint line per drawn floor, 40 tasks with 12 done draws 9 solid floor primitives and 21 wire ones, the label text is drawn, and the progress bar is drawn from the input `Progress` (40 tasks 12 done at progress 0.3 shows 30%, never solid/floors) (FR-004, FR-005, FR-009).
- [ ] T008 [US2] Run T006 and T007; confirm red.
- [ ] T009 [US2] Implement `BuildingViewFactory.Create` height rules (data-model.md BuildingView.FloorsDrawn, BuildingView.HeightFloors, BuildingView.SolidFloors, BuildingView.WireFloors, BuildingView.FloorLines, BuildingView.Label, BuildingView.ProgressFraction ) in `src/MarsTown.Visuals/BuildingViewFactory.cs`; T006 green.
- [ ] T010 [US2] Implement floors, floor lines, label and progress bar painting in `src/MarsTown.Visuals/BuildingPainter.cs`; T007 green.

## Phase 4: User Story 1 - Read a feature's stage from its building (P1)

**Goal**: four stages distinguishable without color, and the roof flag (FR-001, FR-014).

**Independent Test**: four features, one per stage; expected primitives per stage.

- [ ] T011 [US1] Write failing tests in `tests/MarsTown.Visuals.Tests/Views/StageTests.cs`: US1 sc.1 to sc.6 as view facts (blueprint has height 0; hologram at placeholder height; annotated hologram has tasks and no solid; one done is solid with solid floors; all done has `RoofFlag` and no wire floors; some done has no flag) and US1 sc.7 (the last task done changes `RoofFlag`, and the two views are not equal) (data-model.md BuildingView.Stage, BuildingView.RoofFlag ).
- [ ] T012 [US1] Write failing tests in `tests/MarsTown.Visuals.Tests/Painting/StageDifferTests.cs`: the four stages give four different display lists; they differ in fill kind or line style among them (blueprint hatch plus dashed, hologram dotted no fill, annotated dashed plus ticks, solid solid fill) even when all colors are set equal; a flag primitive appears only for a finished building (research R4, FR-001, SC-001).
- [ ] T013 [US1] Run T011 and T012; confirm red.
- [ ] T014 [US1] Implement stage and flag fields in `src/MarsTown.Visuals/BuildingViewFactory.cs` (data-model.md BuildingView.Stage, BuildingView.HeightFloors, BuildingView.RoofFlag); T011 green.
- [ ] T015 [US1] Implement per-stage and flag painting in `src/MarsTown.Visuals/BuildingPainter.cs` (research R4); T012 green; re-run T006 and T007, still green.

## Phase 5: User Story 3 - Survey stakes for Planned specs (P1)

**Goal**: stakes follow the status line until the last task is done (FR-006, FR-007).

- [ ] T016 [US3] Write failing tests in `tests/MarsTown.Visuals.Tests/Views/StakesTests.cs` and `Painting/StakesPaintingTests.cs`: Draft has no stakes; Planned has stakes at blueprint; Planned stays staked through hologram, annotated and solid; the last task done removes stakes and shows the flag; Planned with no plan has stakes and blueprint; Planned and all done has no stakes; a status set by a non-developer is drawn as given (the input carries only the status; the test asserts stakes with no check of who set it); stakes are drawn as primitives distinct from the building (data-model.md BuildingView.Stakes ; US3 sc.1 to sc.5, SC-004).
- [ ] T017 [US3] Run T016; confirm red.
- [ ] T018 [US3] Implement the `Stakes` rule in `src/MarsTown.Visuals/BuildingViewFactory.cs` and stake painting in `src/MarsTown.Visuals/BuildingPainter.cs` (research R6); T016 green.

## Phase 6: User Story 4 - The agent inside the building (P2)

**Goal**: roof cutaway and visible agent (FR-008).

- [ ] T019 [US4] Write failing tests in `tests/MarsTown.Visuals.Tests/Views/CutawayTests.cs` and `Painting/CutawayPaintingTests.cs`: Hodor at a solid building gives `RoofState` Cutaway and an agent label primitive inside; two buildings, only the occupied one has a cutaway; with `AgentInside` removed the roof is whole; at blueprint or hologram the agent is drawn with `RoofState` None and no cutaway; an annotated hologram at progress 0 with an agent has a cutaway over the wireframe (data-model.md BuildingView.RoofState, BuildingView.AgentVisible; US4 sc.1 to sc.4, SC-005, research R7).
- [ ] T020 [US4] Run T019; confirm red.
- [ ] T021 [US4] Implement data-model.md BuildingView.RoofState and BuildingView.AgentVisible in `src/MarsTown.Visuals/BuildingViewFactory.cs` and roof, cutaway and agent painting in `src/MarsTown.Visuals/BuildingPainter.cs`; T019 green.

## Phase 7: User Story 5 - Sprite pipeline (P3)

**Goal**: sprites replace shapes per part and stage, with a shape fallback, and the colony is unchanged (FR-010, SC-007).

- [ ] T022 [US5] Write failing tests in `tests/MarsTown.Visuals.Tests/Sprites/SpritePipelineTests.cs`: a sprite for `SolidFloor` replaces floor shapes with one `SpriteOp` per solid floor and the other parts stay shapes; a missing key falls back to shapes; the empty set equals the shape painting of T010 to T021 byte for byte; a partial set works; the colony JSON read before and after is identical (US5 sc.1 to sc.3, research R9).
- [ ] T023 [US5] Write failing tests in `tests/MarsTown.Visuals.Tests/Sprites/FolderSpriteSetTests.cs`: a temporary folder with `solidfloor.png` gives a `SpriteRef` for `SolidFloor` and nothing for other keys; a missing folder gives an empty set and no exception.
- [ ] T024 [US5] Run T022 and T023; confirm red.
- [ ] T025 [US5] Implement `SpriteKey`, `SpriteRef`, `ISpriteSet`, an empty set and `FolderSpriteSet` in `src/MarsTown.Visuals/Sprites/`; T023 green.
- [ ] T026 [US5] Implement sprite substitution per part in `src/MarsTown.Visuals/BuildingPainter.cs`; T022 green.

## Phase 8: Colony JSON reader and redraw

- [ ] T027 Read feature 003's plan, data-model and the colony JSON schema it produced, and record the actual property names in `specs/012-building-visuals/data-model.md` under a heading "Colony JSON mapping"; if 003 is not planned or built, stop and report (assumption A1).
- [ ] T028 Write failing tests in `tests/MarsTown.Visuals.Tests/Views/ColonyJsonReaderTests.cs` with fixture colony JSON files in `tests/MarsTown.Visuals.Tests/Fixtures/`: one building per feature in colony order; status, stage, counts, progress and `AgentInside` (an agent whose `place` is the id string `construction-site:<feature id>` of that building) are read, using 003's names (`tasks_done` + `tasks_remaining` as the total, `placeholder_height`, hyphenated `stage` such as `annotated-hologram`; see plan A1); unknown extra fields ignored; a missing field gives a clear error naming it; a feature that disappears from the JSON gives no building (FR-012 deletion) (research R10).
- [ ] T029 Write failing redraw tests in `tests/MarsTown.Visuals.Tests/Painting/RedrawTests.cs`: changing the spec status, adding a plan (stage), adding a task, or completing one each gives a different display list for the same feature; the same input twice gives equal lists (FR-012, SC-003).
- [ ] T030 Run T028 and T029; confirm red. Implement `ColonyJsonReader` in `src/MarsTown.Visuals/ColonyJsonReader.cs`; T028 and T029 green.

## Phase 9: Golden images and integration

- [ ] T031 Read feature 004's plan and its image renderer (display list or scene to PNG bytes) and record the entry point in `specs/012-building-visuals/contracts/visuals-api.md`; if none exists, stop and report (research P1, assumption A2).
- [ ] T032 Write the failing golden test in `tests/MarsTown.Visuals.Tests/Golden/GoldenTests.cs` for each SC-006 item: four stages, stakes, floor lines, roof flag, roof cutaway, the 30-floor cap, a sprite fallback; each renders a scene from a colony JSON fixture twice (identical bytes) and compares with `Golden/<name>.png`. Mark with `Category=Golden` (and `Slow` if 004's renderer needs a window).
- [ ] T033 Run T032; confirm red because no approved image exists (research R12).
- [ ] T034 Render the images, show them to the developer beside the approved mockup and the style guide in `docs/style-guide/` if it exists, and store them as `Golden/*.png` only after the developer approves; T032 green. The developer's approval is required; do not store unapproved images.
- [ ] T035 Write a failing scene test in the test project feature 004 created (find via its plan): a colony with the four-stage fixture draws buildings through `BuildingPainter` (not 004's solid and outline placeholder), agents inside show the cutaway, and the colony JSON is unchanged. Run it red, then replace 004's building drawing with `BuildingPainter` through its scene builder; green; re-run 004's tests, still green.

## Phase 10: Polish

- [ ] T036 [P] Run `tools/check.ps1` (build, format, fast suite) and `py tools/complexity.py src/MarsTown.Visuals`; fix anything over the limits.
- [ ] T037 [P] Run `node tools/check-md-links.mjs specs/012-building-visuals` and fix dead links in this folder (the status in `specs/README.md` is the developer's and is not changed by a task).

## Dependencies

- Setup (T001-T003) then Foundational (T004-T005) block everything.
- US2 (T006-T010) first: it fixes the numbers. US1 (T011-T015) and US3 (T016-T018) then follow in order (they edit the same two files); US4 (T019-T021) after them; US5 (T022-T026) after US4 (it must reproduce all shape drawings).
- T027-T030 need feature 003 planned; T031-T035 need feature 004 built.

## Parallel opportunities

T036 with T037; test-writing tasks within a phase (T006 and T007, T022 and T023) touch different files.

## Implementation strategy

MVP is Phase 1 to Phase 4 (US2 and US1): heights and stages. Then stakes, cutaway, sprites, and last the integration with the map.
