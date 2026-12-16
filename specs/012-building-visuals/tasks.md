---

description: "Task list for Building Visuals (feature 012), re-scoped 2026-12-16 as an extension of MarsTown.Scene"
---

# Tasks: Building Visuals

**Input**: Design documents from `specs/012-building-visuals/` (plan.md, spec.md, research.md, data-model.md, contracts/scene-extension.md, quickstart.md)

**Tests**: REQUIRED (constitution III). Every code task is preceded by the test task that covers it, then a "run, see red for the right reason" step. A test that already passes because 004 built the behavior is a characterization test: break the code on purpose once, see it fail, revert. Run with `powershell -NoProfile -File tools/check.ps1 -Only MarsTown.Scene.Tests` (and `-Only MarsTown.Game.Tests`). Commits carry `Red:` lines.

**Organization**: By user story in the plan's Red-Green order (US2, US1, US3, US4, US5), then golden candidates and polish. All code goes into the existing `MarsTown.Scene` and `MarsTown.Game` projects; there is no new project (plan, "Why no MarsTown.Visuals library").

**Golden rule (SC-008)**: no file in `tests/MarsTown.Game.Tests/Golden/*.png` is edited or deleted. New and changed renders go to `Golden/candidates/` and wait for the developer's individual approval. **[MOCKUP]** marks a task whose drawing is covered by the approved `docs/mockups/2026-12-16/` boards. **[MOCKUP NEW]** marks a task that stops until the developer approves a new mockup (research R3).

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Baseline

- [x] T001 Run `tools/check.ps1 -Only MarsTown.Scene.Tests` and `-Only MarsTown.Game.Tests` on the clean branch; confirm green (the awaiting-approval tests are skipped), and note the file list of `tests/MarsTown.Game.Tests/Golden/` so SC-008 can be checked with `git diff --stat -- tests/MarsTown.Game.Tests/Golden` at the end.

## Phase 2: User Story 2 - Height rule remainder (P1)

**Goal**: at least one solid floor above 30 tasks (FR-002, SC-002); the exact-30 boundary proven.

**Independent Test**: scene tests for 1 of 40, 1 of 400, 39 of 40, 40 of 40, exactly 30 tasks and a tentative case.

- [x] T002 [US2] Write failing tests in `tests/MarsTown.Scene.Tests/Scenarios/Us2FloorRuleTests.cs` (with a shared `tests/MarsTown.Scene.Tests/FeatureFixture.cs` that builds a one-feature `ColonyView` from stage, status, done, remaining, tentative and progress): 1 of 40 gives 1 solid floor and 29 outline; 1 of 400 gives 1; 39 of 40 gives 29 solid; 40 of 40 gives 30 solid and 0 outline; exactly 30 tasks gives 30 floors with one floor per task (US2 sc.2); with 40 tasks, 5 merged done and 6 reported (tentative) the tentative part shows at least 1 floor (spec US2 sc.1, research R5).
- [x] T003 [US2] Run T002; confirm red for the right reason (1 of 40 gives 0 solid floors, an assertion); the exact-30 test passes at once, so break `FloorCap` once on purpose, see it fail, and revert.
- [x] T004 [US2] Implement the minimum of 1 floor in both `Floors` overloads in `src/MarsTown.Scene/SceneBuilder.Buildings.cs` (contract "Rules"); T002 green; the existing `Us2ProgressTests` and `Us1TentativeFloorsTests` stay green (10 of 40 still gives 7).

## Phase 3: User Story 1 - Read a feature's stage from its building (P1)

**Goal**: flat blueprint, hologram, task tags (removed 2026-12-16, T054 to T062), lit windows and roof flag (FR-001, FR-003, FR-014, FR-015, FR-016).

**Independent Test**: the six pictures of `stages.png` as a fixture; primitives by part name; signatures without colors.

- [x] T005 [US1] Write failing tests in `tests/MarsTown.Scene.Tests/Scenarios/Us1StagesTests.cs`: stage `blueprint` with no tasks draws a `blueprint` polygon at ground level, dashed, and no `floor_*`, `roof` or wall parts; stage `hologram` with no tasks draws one `floor_hologram` floor, not dashed, and a roof outline; no tasks with a missing or unknown stage draws as the hologram; with tasks the stage is ignored and the floors follow the counts (stage `solid` with 0 done is still all outline); the six stages of `stages.png` give six different primitive signatures when every color is set equal, in the style of `NotByColorAloneTests` (US1 sc.1, sc.2, sc.7, edge cases).
- [x] T006 [US1] Write failing tests in `tests/MarsTown.Scene.Tests/Scenarios/Us1FinishedTests.cs`: 10 of 10 done draws a `roof_flag` (pole and triangle) on the roof and `window` polygons on both visible walls and no outline floors; 9 of 10 draws neither; 4 of 10 with all remaining tentative draws neither (A2); 0 tasks draws neither; the scene before and after the last task is done differs (US1 sc.4 to sc.6, FR-014).
- [x] T007 [US1] Write failing tests in `tests/MarsTown.Scene.Tests/Scenarios/Us1TagsTests.cs`: a feature with tasks and none done draws `task_tag` text `T1` and `T2` in boxes on the left wall at the two lowest floors; with one done, or with no tasks, no tags; a feature with a single task draws one tag (FR-015, research R11). *Superseded 2026-12-16: T054 replaces these assertions with "no tag is ever drawn".*
- [x] T008 [US1] Run T005 to T007; confirm red for the right reason (the parts are missing from a scene that does build, not a compile error: add empty `internal static` stubs that return nothing first).
- [x] T009 [US1] **[MOCKUP]** Implement the blueprint overlay and the hologram box in `src/MarsTown.Scene/SceneBuilder.Stages.cs`, wire them into the no-tasks branch of `Building` in `SceneBuilder.Buildings.cs` in place of `floor_placeholder`, and add the mockup colors to `Palette.cs`; T005 green. Update the one 004 assertion this changes, `Us1ColonyTests` sc.1 (a Draft blueprint is flat: its `blueprint` part replaces the roof at placeholder height), and `Us2ProgressTests` sc.2 (`floor_placeholder` becomes `floor_hologram`), each with a comment naming 012; tell Picard to add a History line to 004 (do not edit `specs/004-map-ui-shell`). Check `SampleSheet.cs` still labels its drawings and `Us6SampleSheetTests` stay green.
- [x] T010 [US1] **[MOCKUP]** Implement the roof flag and the lit windows in `src/MarsTown.Scene/SceneBuilder.Finish.cs` and call them from `Building`; T006 green; `Us2ProgressTests` and the presence tests stay green.
- [x] T011 [US1] **[MOCKUP]** *(code removed by T057)* Implement the task tags in `src/MarsTown.Scene/SceneBuilder.Stages.cs` (text through `BitmapFont`); T007 green; run all Scene tests, including `NotByColorAloneTests`, green.

## Phase 4: User Story 3 - Survey stakes for Planned specs (P1)

**Goal**: stakes follow the status line until the last task is done (FR-006, FR-007, SC-004).

**Independent Test**: a Draft and a Planned spec at each stage.

- [x] T012 [US3] Write failing tests in `tests/MarsTown.Scene.Tests/Scenarios/Us3StakesTests.cs`: Draft has no `stake` at any stage (a Draft with a plan is a hologram without stakes); Planned blueprint has four `stake` lines and four `stake_flag` polygons at the footprint corners and a `blueprint_grid`; Planned stays staked at hologram, annotated, in progress and 10 of 40 tasks; Planned with the last task done has no stakes and has the `roof_flag`; In progress is staked and Built and Done are not (spec question, recommendation); an unknown or missing status has none; status is compared ignoring case; `status_synced` false changes the stale mark and not the stakes; stakes and flag never appear together; a Planned and a Draft scene differ with colors ignored (US3 sc.1 to sc.6, FR-007, SC-004).
- [x] T013 [US3] Run T012; confirm red for the right reason (stub returns nothing; the assertions fail).
- [x] T014 [US3] **[MOCKUP]** Implement the stakes and the blueprint grid in `src/MarsTown.Scene/SceneBuilder.Stakes.cs` from `FeatureView.Status` and call them from `Building`; T012 green; re-run T005 to T011, still green.

## Phase 5: User Story 4 - The agent inside the building (P2)

**Goal**: a cutaway only on a building with a roof (FR-008, SC-005); the real drawing once its mockup exists.

- [x] T015 [US4] Write failing tests in `tests/MarsTown.Scene.Tests/Scenarios/Us4CutawayRuleTests.cs`: an agent at a blueprint building (by `place` and by a presence row) draws its figure and no `cutaway` part; at a hologram building the same, and the `floor_hologram` roof outline stays; at an annotated hologram with progress 0 a `cutaway` part replaces the roof; at a solid building the same (004's `Us3CutawayTests` unchanged); two buildings with one agent give one cutaway (US4 sc.1, sc.2, SC-005).
- [x] T016 [US4] Run T015; confirm red for the right reason (004 draws `cutaway` at every stage).
- [x] T017 [US4] Implement the `HasRoof` condition in `Roof` in `src/MarsTown.Scene/SceneBuilder.Buildings.cs`; T015 green; `Us3CutawayTests`, `PresenceSceneTests` and the presence golden test stay as they were (the golden's skip, if any, comes from Phase 7).
- [ ] T018 [US4] **[MOCKUP NEW]** STOP: the real roof cutaway of a solid building has no approved mockup (research R3). Ask the developer for one (roof open on a finished and on a partly built building, agent visible, 004's dashed outline as the baseline); do not build T019 to T021 until it is approved. If the developer decides the placeholder is enough, mark T019 to T021 as dropped in History.
- [ ] T019 [US4] After T018: write failing tests for the approved cutaway in `Us4RealCutawayTests.cs`, with its parts and counts taken from the approved mockup (US4 sc.3).
- [ ] T020 [US4] Run T019; confirm red for the right reason.
- [ ] T021 [US4] **[MOCKUP NEW]** Implement the real cutaway in `src/MarsTown.Scene/SceneBuilder.Buildings.cs` (or a new partial file) in place of the dashed placeholder; T019 green; `Us3CutawayTests` updated for the new part name with a comment naming 012.

## Phase 6: User Story 5 - Sprite pipeline (P3)

**Goal**: sprites replace shapes per part, with a shape fallback, and the colony view is unchanged (FR-010, SC-007).

- [x] T022 [US5] Write failing tests in `tests/MarsTown.Scene.Tests/Sprites/SpriteSceneTests.cs`: `SceneBuilder.Build(view, ticker, farm, new EmptySpriteSet())` equals `Build(view, ticker, farm)` primitive for primitive; a set with `SolidFloor` replaces the `floor_solid` polygons by one `SpritePrimitive` per solid floor and leaves every other part as shapes; a set with only `Roof` works (partial set); a missing key falls back to the shapes; the `ColonyView` read before and after is equal (US5 sc.1 to sc.3, SC-007).
- [x] T023 [US5] Write failing tests in `tests/MarsTown.Scene.Tests/Sprites/FolderSpriteSetTests.cs`: a temporary folder with `solidfloor.png` (generated bytes with the PNG signature) gives a `SpriteRef` for `SolidFloor` and null for the others; a file without the signature, or a missing folder, gives null and no exception.
- [x] T024 [US5] Run T022 and T023; confirm red (compile-only stubs for `SpriteKey`, `ISpriteSet`, `EmptySpriteSet`, `FolderSpriteSet`, `SpritePrimitive` and the `Build` overload that return wrong values come first, so red is an assertion).
- [x] T025 [US5] Implement `src/MarsTown.Scene/Sprites/` (`SpriteKey`, `ISpriteSet`, `EmptySpriteSet`, `FolderSpriteSet`), `SpritePrimitive` in `Primitives.cs` and the `Build` overload; T023 green; handle the new primitive type in any switch over primitives (`NotByColorAloneTests` signatures, the scene serialization used by `Us1ColonyTests`).
- [x] T026 [US5] Implement sprite substitution per part in the new partial files and `SceneBuilder.Buildings.cs`; T022 green; all earlier tests green.
- [x] T027 [US5] Write failing tests in `tests/MarsTown.Game.Tests/SpriteRenderTests.cs`: a scene with one `SpritePrimitive` pointing at a PNG generated in a temporary folder draws those pixels at its bounds; an undecodable file draws nothing and does not throw; `--render <colony.json> --sprites <folder> <out.png>` uses the folder and reports a missing folder with exit 2 as 004's other options do; `PolishTests` (no asset files in the projects) stays green because the test PNG is generated at run time.
- [x] T028 [US5] Run T027; confirm red for the right reason.
- [x] T029 [US5] Implement sprite drawing in `src/MarsTown.Game/PrimitiveRenderer.cs` and the `--sprites` option in `src/MarsTown.Game/Program.cs`; T027 green.

## Phase 7: Golden candidates (never edit an approved image)

- [x] T030 [US1] Add fixtures `tests/MarsTown.Scene.Tests/Fixtures/stages.json` (six features as in `stages.png`: Draft blueprint, Planned blueprint, plan only, tasks none done, 5 of 10, 10 of 10) and `height.json` (5 tasks 2 done, 12 of 12, exactly 30, 40 with 12 done), and write the failing golden tests `tests/MarsTown.Game.Tests/StagesGoldenTests.cs` (`Stages_match_the_approved_golden`, `Height_cases_match_the_approved_golden`) using `GoldenTests.AssertGolden`; run them; confirm red because no approved image exists.
- [x] T031 [US1] Render both scenes into `tests/MarsTown.Game.Tests/Golden/candidates/stages.png` and `height.png` and mark the two tests `Skip = "awaiting developer approval of the candidate image in Golden/candidates/<name>.png"`; add a sprite candidate `sprites.png` (generated PNGs, a partial set) and a golden test for the shape fallback (`SC-006`).
- [x] T032 Run every golden test (`-Only MarsTown.Game.Tests`) and list which existing ones now fail (research R2 expects `three-specs`, `progress`, `cutaway`, `tentative`, `presence`, `stale`, `ticker`, probably `sample-sheet`, and the waiting `farm` candidate; `empty` and `desk-*` should not); for each, render the new scene into `Golden/candidates/<name>.png` (the approved file stays untouched), mark that test awaiting approval with the same skip text, and record the list in History. Confirm with `git diff --stat -- tests/MarsTown.Game.Tests/Golden` that no existing `Golden/*.png` changed (SC-008).
- [ ] T033 STOP, owed to the developer: show each candidate beside `docs/mockups/2026-12-16/stages.png`, `agents.png` and `docs/style-guide/buildings.md`; the developer approves or rejects each image individually (SC-001, SC-004 and SC-006 rest on it). For each approved image, Picard moves it into `Golden/` and removes that test's `Skip`; an agent never moves an image up.

## Phase 8: Polish

- [x] T034 [P] Run `tools/check.ps1` (build, format, fast suite) and `py tools/complexity.py src/MarsTown.Scene src/MarsTown.Game`; fix anything over the limits (split a partial file rather than raise a limit).
- [x] T035 [P] Run `node tools/check-md-links.mjs specs/012-building-visuals` and fix dead links in this folder (the status in `specs/README.md` is the developer's and is not changed by a task); add the changed-golden list and the 004 test changes to spec.md History.
- [x] T036 [P] Run `quickstart.md` end to end and list the owed items (T018 mockup, T033 approvals).

## Phase 9: User Story 6 - A building on its lot, inset (P2, added 2026-12-16)

**Goal**: a `lot` of the full 2 by 2 and a body inset by 1/4 tile (FR-017 to FR-020, SC-009 to SC-011, decisions D1 to D7). Heights, floors, tiles and layout do not change. **[MOCKUP]** is waived by the developer: no task waits for approval; images are candidates (SC-008, SC-011).

**Independent Test**: scene tests on coordinates (the body diamond is the lot diamond moved in), hover on the margin, unchanged heights and spots; the candidates.

- [ ] T037 [US6] Write failing tests in `tests/MarsTown.Scene.Tests/Scenarios/Us6LotTests.cs` (shared `FeatureFixture`): for a feature at each stage (blueprint, hologram, annotated, 4 of 10, 10 of 10, 40 tasks) there is exactly one `lot` polygon of kind `building` that is the full 2 by 2 diamond at ground level and is the first primitive of that object; the lowest ground points of the body (`floor_*`, `blueprint`, `floor_hologram`, `roof`) are the lot corners moved in by 1/4 tile (pins: the left-corner x is 16 px right of the lot's, the right-corner x is 16 px left, the top is 8 px lower, the bottom is 8 px higher); no body primitive (walls, roof, floor lines, tags, windows, flag, stakes excepted; the task tags are gone, T057) has a ground point outside the inset diamond; the `lot` has a plain, not dashed, edge (FR-017, SC-009, US6 sc.1, sc.2).
- [ ] T038 [US6] [P] Write failing pin tests that the old values stay (characterization first, then red for the right reason after T041): the floor count, the solid and outline heights in px (4 px per floor, cap 30), the `roof` height above the ground, the placeholder and hologram heights, the building's `MapObject` tile and size (still `BuildingSize` 2), `MapPlaces.BuildingSpot` (the lot's center), the label anchor x and the bar, STALE and finding tag positions (US6 sc.3, sc.5, sc.7, SC-010). Take the expected numbers from a scene built before the change, recorded in the test as literals.
- [ ] T039 [US6] [P] Write failing tests in `Us6LotTests.cs` and `Us3StakesTests.cs`: the four `stake` lines stand at the lot's corners (not the body's), the `blueprint_grid` lies inside the inset blueprint, stakes and flag never show together (US6 sc.4, FR-018); two buildings in a row and two rows leave 1.5 tiles of bare ground between bodies (US6 sc.2) and never overlap, for 1 to 40 buildings.
- [ ] T040 [US6] [P] Write failing hover tests in `tests/MarsTown.Scene.Tests/Scenarios/Us6HoverTests.cs`: `Hover.At` names the building with the mouse on the lot's margin (a point inside the lot, outside the body), on the body, and on a raised wall; it names nothing just outside the lot (one pixel beyond an edge) and nothing in the 1-tile gap between two lots; a click selects through the same object; the sleeping, house, colony center and office hits are unchanged (US6 sc.6, sc.9, FR-019, FR-020).
- [ ] T041 [US6] Run T037 to T040; add compile-only stubs first (`Layout.BuildingInset`, `Layout.BuildingBody(Tile)` returning the old full diamond, a `Lot` method that returns nothing) so the red is an assertion: the lot is missing, the body is not inset, the margin hover test passes only if the lot exists. Confirm red for the right reason.
- [ ] T042 [US6] Implement `Layout.BuildingInset` (1/4 tile) and a quarter-tile fixed-point `Layout.ProjectQuarter` in `src/MarsTown.Scene/Layout.cs` and `Shapes.Inset(Tile, size, inset, lift)` in `Shapes.cs` (integer math, no floats, the same points for the same input); unit tests for the corner math (16 px by 8 px) green.
- [ ] T043 [US6] Implement the lot in `src/MarsTown.Scene/BuildingDrawing.cs` (a `LotDrawing` partial if the complexity limit needs it): a `lot` polygon of the full 2 by 2 with a new `Palette.Lot` (ground tone, plain thin edge; never the only difference, FR-016 of 004) as the first primitive of the object; T037 lot tests green.
- [ ] T044 [US6] Switch every body drawing to the inset diamond: the floors and floor lines, tentative and outline floors, the roof and `cutaway` (`BuildingDrawing.cs`), the blueprint, grid and hologram (`StageDrawing.cs`; if T057 has not run yet, move nothing for the tags, they are deleted there), the roof flag and windows (`FinishDrawing.cs`) and the sprite bounds (`Sprites/SpriteDrawing.cs`), all through one helper so no drawing keeps `Layout.BuildingSize` for the body; the stakes stay on the lot (`StageDrawing.cs` stakes). T037, T038 and T039 green; 004, 005, 006, 009, 012 and 014 scenario tests stay green except pins that read the old body corners (update only those, with a comment naming 012 US6).
- [ ] T045 [US6] Check hover and hit areas and the agent: `Hover.At` and the building hit use the lot polygon, the agent figure and the presence welding still stand at the lot center; T040 green; the 005 and 009 tests that stand figures at the building spot stay green.
- [ ] T046 [US6] Re-check clearances: tests (or extended `LayoutTests`) show every body diamond sits inside its lot, no lot overlaps the farm (008 `FarmFootprint` for 0 to 40 buildings), the offices, the colony center, the house row or an alien site (all unchanged); 008 US5's own tests stay green (this change does not edit them).
- [ ] T047 [US6] Update the sample sheet scene so the building row draws a lot; confirm `NotByColorAloneTests` (the lot differs by edge and fill, not only color) and the hover-label tests ("no label at rest") stay green; run all Scene tests.
- [ ] T048 [US6] Render the images below into `tests/MarsTown.Game.Tests/Golden/candidates/` (`--render`, the candidate mechanism of T031/T032); mark their golden tests awaiting approval with the existing skip text; never edit `Golden/*.png`. Render the `stages` fixture first so the developer can see the margin (D7). Candidates (the full list is in plan.md "Images that change"): three-specs, tentative, progress, cutaway, stale, ticker, sample-sheet, presence, farm, stages, height, sprites, and each alien-*, wrights-*, workplaces-* and desk-* image whose fixture holds a feature building (run `-Only MarsTown.Game.Tests` and list the failures; the ones without buildings, `empty`, are unchanged).
- [ ] T049 [US6] Run every golden test and list, in History, which approved images now differ and which stayed the same; `git diff --stat -- tests/MarsTown.Game.Tests/Golden` shows only `candidates/`.
- [ ] T050 [US6] [P] Style guide and mirror are updated by the amendment; after the build, check `docs/style-guide/buildings.md` against the candidates and correct the pixel numbers if the developer changed D1 (the margin is one constant).
- [ ] T051 [US6] [P] Run `tools/check.ps1` and `py tools/complexity.py src/MarsTown.Scene src/MarsTown.Game`; split a partial file rather than raise a limit. Run `node tools/check-md-links.mjs specs/012-building-visuals`.
- [ ] T052 STOP, owed to the developer (does not block T037 to T051): the candidates above; Picard promotes each approved image, an agent never moves one up. With "no approval wait", the work continues and Picard promotes the batch when the developer has looked.

### Dependencies (Phase 9)

- T037 to T040 first (different test files, so [P]); T041 after them. T042 then T043 (the lot), T044 (the body) after T043; T045 and T046 after T044; T047 after T044; T048 and T049 need T043 to T047. T050, T051 last.
- Phase 9 needs the tile layout of 004 and 008 only as constants; it can be built any time after Phase 7. It changes the same drawing files as 004's amendment (hover labels, bars) and 008 US5 (farm depth), so merge main before starting and re-run the full suite after.

## Dependencies

- T001 first. US2 (T002-T004) is independent and goes first because it is small and changes no picture.
- US1 (T005-T011) before US3 (T012-T014): T012 needs the finished flag and the blueprint grid's footprint. US4 (T015-T017) after US1 (needs the hologram box). T018-T021 wait on the developer's new mockup.
- US5 (T022-T029) after US1, US3 and US4, because it replaces their parts; T027-T029 need T025.
- Phase 7 needs every drawing task it renders (T004, T009-T011, T014, T017, and T029 for the sprite image); T033 is the developer's.

## Parallel opportunities

T005, T006 and T007 write different test files. T034 to T036 are independent.

## Implementation strategy

MVP is T001 to T011: the rounding rule, the stage drawings and the finished look. Then stakes (T012-T014), the cutaway rule (T015-T017), the golden candidates for those (T030-T032), and last the sprite pipeline (T022-T029 can run in parallel with Phase 7 by a second agent). T018 to T021 and T033 wait on the developer.

- [ ] T053 **Waits for 004 T081**. After it is merged: run T046's clearance tests (they use the constants) and the lot, stake, stage and hover tests (`BuildingTile(0)` based) and confirm they pass; check the lot of building 0 and the first row against the offices at (4, 2) and (8, 2) and the colony center (0, 2) (4 tiles of ground between). Images: `stages`, `height`, `sprites` and the inset candidates have buildings and are re-rendered as `*.firstrow.png` by 004 T082's procedure (any 012 image already awaiting approval is re-rendered, not a new file). No constant is changed here.

## Phase 10: Remove the task tags T1 and T2 (added 2026-12-16; US1, FR-015)

**Goal**: the developer's amendment "Make an amendment to remove that micro-feature" (spec History, research R13, plan "Task tag removal"). No tag is ever drawn; a feature with tasks and none done is told from a plan-only feature by its drawing: one outline floor per task (4 px each, up to 30) with a faint floor line at each boundary under an outline `roof`, and the task count in its label; a plan-only feature is the low one-floor `floor_hologram` box with no lines and no count (with one task only the label differs). Numbering continues after the inset tasks (T037 to T052) and T053, which are not renumbered. **[MOCKUP]** is waived: this removes drawing and the style guide already says so. Images are candidates (SC-008).

**Independent Test**: scene tests on part names and text over every stage; the five candidates.

- [ ] T054 [US1] Write the failing test first in `tests/MarsTown.Scene.Tests/Scenarios/Us1TagsTests.cs` (the file is rewritten; T007's assertions that tags exist are replaced on purpose, with a comment naming this amendment): for a feature at every stage (blueprint, hologram, 1 task, 2 tasks, 8 tasks and 40 tasks none done, 1 of 8 done, tentative, 10 of 10, Planned and Draft status, an agent inside) and for the three fixtures `progress.json`, `cutaway.json` and `stages.json`, no primitive has the part `task_tag` or `task_tag_box`, and no `TextPrimitive` of a `building` object has the text `T1` or `T2` (a label that reads "T1" in a feature name is not a tag: the test checks the part names and uses a name like `Tag fix` in one case so a name is not mistaken). Red now, because the tags exist for a feature with tasks and none done.
- [ ] T055 [US1] Run T054; confirm red for the right reason (an assertion that finds `task_tag` parts of the 8-task, 2-task, 1-task and fixture cases; not a compile error).
- [ ] T056 [P] [US1] Write the characterization tests of what distinguishes a task-bearing feature, in `tests/MarsTown.Scene.Tests/Scenarios/Us1StagesTests.cs` (or a new `Us1TaskStageTests.cs`): 8 tasks none done against a plan-only feature give different primitive signatures with every color set equal (`NotByColorAloneTests` style); 8 tasks draw 8 `floor_outline` floors, 7 `floor_line` pairs and a `roof`, the plan-only one a single `floor_hologram` and no `floor_line`; the label of the first ends in the task count and the second has none; with exactly 1 task the two bodies have the same ground points and height and only the label differs (pin, so the weak case is recorded). Most pass at once (004 built them): break the floor drawing once on purpose, see each fail, revert.
- [ ] T057 [US1] Implement the removal in `src/MarsTown.Scene/StageDrawing.cs`: delete `TaskTags`, the `TagCount` constant and `using System.Globalization` if nothing else needs it; delete the call in `BuildingBody` in `src/MarsTown.Scene/BuildingDrawing.cs` and fix its summary ("floors with tags or the finished look" becomes "floors or the finished look") and the type summary of `StageDrawing`. No palette entry goes (the tags used `LabelBox` and `Hologram`). T054 and T056 green; run all Scene tests, including `NotByColorAloneTests`, `Us1StagesTests`, `Us1FinishedTests`, `Us3CutawayTests` and the presence tests, green. Keep each partial file under the complexity limits.
- [ ] T058 [US1] Refresh the scene pins: list every test that fails or whose literals counted primitives or positions of a tasks-none-done building (the T038 pins, if taken before T057, the sample sheet, the hover and lot tests on `stages.json`); change only those literals, each with a comment naming this amendment, and re-take them from the scene built after T057; the agent-inside, stale and finding-tag positions do not move.
- [ ] T059 [US1] Render the images that change into `tests/MarsTown.Game.Tests/Golden/candidates/` (`--render`, the T031/T032 mechanism) and mark their golden tests awaiting approval with the existing skip text: `progress` (`Progress_at_none_some_all_and_forty_tasks_...`), `cutaway`, `hover-overlap`, `stages` and `sprites` (the sprite fallback render of `stages.json`). Each has a building with tasks and none done: `progress.json` 001-none-done (0 of 10), `cutaway.json` 003-colony-model (0 of 8), `stages.json` 004-tasks (0 of 8). If T048 already rendered one of these as an inset candidate, re-render that same candidate file (one file per name, now with the inset and without the tags). Run every golden test (`-Only MarsTown.Game.Tests`) and list in History which approved images now differ: the expected list is exactly those five; any other failure is a surprise to report. Never edit `Golden/*.png`: `git diff --stat -- tests/MarsTown.Game.Tests/Golden` shows only `candidates/`.
- [ ] T060 [P] [US1] After the build, check `docs/style-guide/buildings.md` against the candidates (the amendment already says the task tags are gone and what the annotated hologram is); run `dotnet run --project src/MarsTown.Docs.Cli -- generate` if the page changes. The board `docs/mockups/2026-12-16/stages.png` and `Stages.dc.html` still show the tags; they are history and are not redrawn unless the developer asks.
- [ ] T061 [P] Run `tools/check.ps1` and `py tools/complexity.py src/MarsTown.Scene src/MarsTown.Game`; `node tools/check-md-links.mjs specs/012-building-visuals`; add the list from T059 and the changed tests to spec.md History.
- [ ] T062 STOP, owed to the developer (does not block T054 to T061): the five candidates above, individually; Picard promotes each approved image, an agent never moves one up. With "no approval wait" the work continues and Picard promotes the batch when the developer has looked.

### Dependencies (Phase 10)

- T054 first, then T055 (T054 and T056 are different tests, so T056 may be written in parallel and runs after T055); T057 after both; T058 after T057; T059 after T058; T060 and T061 last. Phase 10 runs after Phase 9 (T037 to T052) so `StageDrawing.cs` and `BuildingDrawing.cs` are touched once in the inset order; if it is built first, T044 simply has no tags to move. It needs no other feature and changes no 004 to 011 or 014 test beyond pins that count a tag (T058).
