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

## Phase 12: Amendment 2026-12-16 - pan, zoom about the mouse, hover-only labels, the colony center (US7 to US10)

004 stays Done. None of these tasks is done. Tiles are in Watney coordinates. Camera tasks (T044 to T051) need no mockup. Drawing tasks are marked **[MOCKUP]** and wait for T052 (the developer's approval of `docs/mockups/2026-12-16/Hover.dc.html`, including D1 to D6). Approved golden images are never edited: new candidates only (plan, "Images that change"). Run scene tests with `pwsh tools/check.ps1 -Only MarsTown.Scene.Tests`.

### Camera (no mockup)

- [x] T044 [P] [US7] Write failing tests in `tests/MarsTown.Scene.Tests/CameraPanTests.cs`: `Camera.Drag(start, current)` moves every point by the mouse delta (sc.1: press (600, 300), drag to (650, 280) gives +50, -20); a drag keeps the grab point under the mouse after a zoom; no movement gives the same camera. Add the method signature that throws `NotImplementedException` first so it compiles; run red for the right reason. **Built tests that change**: none.
- [x] T045 [US7] Implement `Camera.Drag`; green.
- [x] T046 [P] [US7] Write failing tests in `tests/MarsTown.Scene.Tests/CameraLimitTests.cs` against a `BoardBounds` rectangle and the map area: after a drag, an arrow key, a zoom out and a zoom in the board's bounding box always keeps at least 96 px inside the map area on each axis (a loop over many moves and zooms asserts the invariant every step); the view stops at the limit and does not jump back (sc.2); an arrow key toward the edge at the limit changes nothing (sc.3); a zoom out that moves the limit brings the view back (sc.4); an empty colony (only the data core's ground) obeys the same limit. `Scene.BoardBounds` is the bounding box of the `ground` primitives (test with a scene). Run red.
- [x] T047 [US7] Implement `Scene.BoardBounds` and `Camera.Limit`, call it from `Pan`, `Drag` and `Zoom`; green. **Built tests that change**: none expected (`CameraHoverTests` pan and zoom from the default view stay inside the limit); if the default view is out of the limit for a tiny scene, that test changes on purpose and is named.
- [x] T048 [P] [US8] Write failing tests in `tests/MarsTown.Scene.Tests/CameraZoomAtTests.cs`: `ZoomAt(steps, mouse, board)` leaves the world point under the mouse within 1 px of its screen point (sc.1, several mouse points and scales); a mouse over the dark space or the ticker strip zooms about the map-area center (sc.2); at scale 2 or 0.5 the camera is returned unchanged, offset included (sc.3); the limit applies after the zoom (sc.4); a mouse outside the window counts as not over the board. **Deliberate-break pins** (already built): the 0.5 to 2 clamp and the 0.1 step are pinned by `Zoom_is_clamped_to_half_and_double` and the wheel test; confirm by changing `MaxScale` to 2.5 and `ZoomStep` to 0.2 and seeing those tests fail, then revert. Run red.
- [x] T049 [US8] Implement `Camera.ZoomAt` and the "over the board" test (a point inside a `ground` polygon or an object body); green.
- [x] T050 [US7] [US8] Write failing tests in `tests/MarsTown.Game.Tests/MapSessionTests.cs`: `BeginDrag`, `DragTo`, `EndDrag` move the session's camera; a drag with the left or right button does nothing; `Wheel(steps, mouse)` zooms about the mouse; the session ignores drags and wheel while the desk is open; losing focus ends a drag. Run red; implement in `MapSession`; green.
- [ ] T051 [US7] [US8] Wire `MapWindow` to `Mouse.MiddleButton` and the wheel with the mouse position (no test possible without a display; the logic is in T050; walk quickstart steps 6 to 8 and tick when done).

### Hover labels

- [x] T052 [US9] [US10] Mockup gate (approved by the developer 2026-12-16, "Hover.png is approved", with D1 to D6 as recommended): the Hover board is drawn (`Hover.dc.html`, `hover.png`, panels 1 to 10, D1 to D3 and G1 to G10) and awaits the developer's approval, with D1 to D6 answered. Picard records the approval here; the **[MOCKUP]** tasks below do not start before it.
- [x] T053 [US9] **[MOCKUP]** Write failing tests in `tests/MarsTown.Scene.Tests/Scenarios/Us9HoverLabelTests.cs`: sc.1 for every kind in `SampleSheet.DrawnKinds` (building, house, agent, data-core, colony-center) and for the farm, offices, alien and workplace figures: the scene built from each sample colony with no hover has no primitive of part `label` or `label_box` (**the test that fails when a kind draws its label at rest**, FR-022; it iterates the sample colonies of `SceneOutputPinTests` so a future kind with a sample is covered, and a second test fails naming a kind that appears in `ObjectKinds.All` with no hover-label test entry); a source scan test fails when a drawing file in `MarsTown.Scene` or `MarsTown.Farm` writes `label_box` or `Text("label"` outside `Shapes.Label`; sc.2 `scene.WithHover("building:...")` has that building's label with the full name and task count and no other label; sc.3 the farm's title appears only on hover; sc.7 a long name is not shortened on hover. Run red: today every label is in `Primitives`.
- [x] T054 [US9] **[MOCKUP]** Implement `Scene.Labels`, route `Shapes.Label` into it (all call sites: `AgentDrawing`, `BuildingDrawing`, `FarmDrawing`, `PresenceDrawing`, `SceneBuilder` data core, `WorkplaceDrawing`) and `Scene.WithHover`; green. **Built tests that change on purpose** (plan, "Built tests that change"): each reads its label from `scene.WithHover(id)` and also asserts absence at rest; update `Pins/scene-pins.txt` from the path the failure names. Run the whole fast suite; list every test the red run names in the commit message.
- [x] T055 [P] [US9] **[MOCKUP]** Write failing tests in `tests/MarsTown.Scene.Tests/Scenarios/Us9HoverTargetTests.cs` for `Hover.ObjectAt`: the topmost body wins (a figure in front of a building gives the figure; on the wall away from it, the building) (sc.4); a point on a label that sits over another object gives that object, never the label (sc.5); ground and empty space give null; an alien gives its id and a tooltip but `WithHover` adds no label (sc.6); moving the point from one object to another changes the id at once; no hover while a drag is in progress, over the ticker strip, outside the window or with the desk open (a session-level test in T058). Run red; implement `ObjectAt`; green. **Built tests that change**: `CameraHoverTests` hover cases keep passing through `At`.
- [x] T056 [US9] **[MOCKUP]** Write failing tests in `TooltipTests.cs` and `Us9HoverTargetTests.cs` for D1 as approved (proposed: the tooltip chip is skipped when its text equals the label; kept for an alien's worktree and branch, a Wright's worktree and an office's findings); run red; implement; green. If the developer chooses the alternative (one chip, label first line), the tests are rewritten before this task starts.
- [x] T057 [US9] **[MOCKUP]** Write failing tests in `MapSessionTests`: `session.SceneAt(mouse)` returns `Scene.WithHover` of the object under the mouse and the tooltip, and no label while dragging, over the ticker, outside the window or with the desk open (D3); implement; wire `MapWindow.Draw` to it; green.
- [x] T058 [US9] **[MOCKUP]** Write failing tests in `tests/MarsTown.Game.Tests` for `--hover <object-id>` on the render command (contracts/game-command.md): the PNG differs from the one without it only inside the label; a bad flag gives exit 2; an unknown id gives the scene with no label and exit 0; the same input gives byte-identical PNGs. Run red; implement in `Program.cs`; green.
- [x] T059 [US9] **[MOCKUP]** Write failing tests in `Us6SampleSheetTests.cs`: the sheet has an at-rest band (no label primitives) and a hovered band (one label per drawn kind, its text the kind's sample label); captions stay (G4); `MissingDrawings` is unchanged. Run red; implement in `SampleSheet.cs`; green. **Built tests that change**: `Sc1_the_sheet_draws_and_labels_every_kind...` (the caption assertions stay, a label-at-rest assertion is added).

### The colony center

- [x] T060 [US10] **[MOCKUP]** Write failing tests in `tests/MarsTown.Scene.Tests/Scenarios/Us10ColonyCenterTests.cs`: sc.1 every colony, an empty one and one built from the older JSON with no `colony-center` object, has a `colony-center` object at tile (0, 2) (moved from (-2, 0) 2026-12-16; pins computed from `Layout.ColonyCenterTile`, one literal), 2 by 2, whose footprint overlaps none of the data core, the audit and review offices, the house row (for 1 to 10 agents), the farm, the buildings (4 per row, 13 rows) and the alien sites; sc.2 with Picard present his figure stands inside and the roof is cut away, with Picard absent the roof is cut away too only when someone is inside (none: roofed); sc.4 no error; one drawing path serves the map and the sheet (sc.5); sc.3 the label is "Colony center · Picard" when hovered. Run red; add `Layout.ColonyCenterTile` and `ColonyCenterDrawing` (move the sheet's plaza into it); green. **Built tests that change**: `Us6SampleSheetTests`, `SceneOutputPinTests` pins, `LayoutTests` (free-tile checks gain the center).
- [ ] T061 [US10] Not built here (open with the developer, Picard asked): beacons on the map or at the center, the desk screen, where waiting items are acted on. No task until answered; this story and T060 hold whichever way those go.

### Goldens, docs, close

- [x] T062 [US9] [US10] **[MOCKUP]** Write the failing golden tests for the new candidates (never editing an approved file): for each approved image listed in plan.md "Images that change" a candidate `Golden/candidates/<name>.hover.png` rendered with no labels and the center, its test skipped by name `awaiting developer approval`, plus `hover-building`, `hover-house`, `hover-agent`, `hover-data-core`, `hover-farm`, `hover-colony-center`, `hover-overlap` (rendered with `--hover`). Run the existing golden tests: each approved image whose scene changed now fails; confirm the list equals the plan's list, mark those tests skipped by name (as `LayoutMoved`), and keep the old files. Candidates wait for the developer (D6).
- [x] T063 [US9] Style guide: the hover rule and the camera section are in `docs/style-guide/map.md` (written 2026-12-16 with this amendment); after T052, update the placement wording and the colony center tile (0, 2), add `hover.png` as an approved mockup, regenerate the mirror with `dotnet run --project src/MarsTown.Docs.Cli -- generate`.
- [ ] T064 [P] Check `agents.md`, `farm.md`, `aliens.md` and `buildings.md` for text that says a label is shown at rest; one-line pointer to the map.md rule in each (only after the other agents' edits to those files are merged).
- [ ] T065 Tell every other spec that draws a labeled object (005, 008, 009, 010, 012, 014) that its label is now a hover label (a one-line History entry each, by their owners); no code change owed beyond T054.
- [x] T066 Update `quickstart.md` steps 6 to 8 with the real results; run `pwsh tools/check.ps1` and `tools/tdd_check.ps1` (every `feat:` commit has a `Red:` line); update the spec Status and History and `specs/README.md`.
- [ ] T067 [P] Walk US7 to US10 in the window with a folder of 14 features: pan to every limit, zoom at the corners, hover each kind; note anything for the developer.
- [x] T068 Re-run the pan limit tests after the Watney coordinates conversion lands (the board bounds move with the origin).
- [ ] T069 Developer acceptance of US7 to US10 (his, not a task for an agent).

### Dependencies (Phase 12)

- T044 to T051 are independent of the mockup and of the hover tasks; T044 then T045; T046 then T047 (needs `Scene.BoardBounds`); T048 then T049 after T047; T050 after T049; T051 last.
- T052 gates T053 to T060 and T062. T053 then T054 (every other hover task builds on `Scene.Labels`); T055 and T056 after T054; T057 after T055; T058 after T057; T059 after T054; T060 after T054 (labels) and the approved panel 9; T062 after T054, T059 and T060.
- T063 after T052. T066 last.
- The Watney coordinates conversion (Wright) is independent: it changes tile numbers only; T060's tile was (-2, 0), now (0, 2) (2026-12-16); both are in the new coordinates.
- [x] T070 Guard: `PolishTests.Every_acceptance_scenario_of_spec_004_has_a_test` counts the headings "### User Story N" and asserts 6. The amended stories are headed "### Amended Story 7" to "10" so the guard stays green while they are unbuilt (it would otherwise name every new scenario). When T044 to T062 are built: rename the headings to "### User Story N", change the test's count to 10 and check that each scenario has a test named `Us7_sc1_...`, `Sc1_...` in a `Us9...Tests` class and so on (the test names in T044 to T062 follow that pattern). A built test changes on purpose.

### Resize, maximize and full screen (US11; no mockup)

- [x] T071 [P] [US11] Write failing tests in `tests/MarsTown.Scene.Tests/Scenarios/Us11ResizeTests.cs`: `SceneBuilder.Build(view, ticker, new Size(w, h))` for 800x600, 1920x1080, 3440x1440 and 1080x1920 gives a scene of that size, the ticker strip anchored at the bottom and as wide as the window, the banner centered, every ticker line inside the width (a long line ends in an ellipsis), the world primitives (ground, objects) identical to the 1280 by 720 build (same scale, nothing stretched); the default overload gives today's scene (sc.1, sc.4; **deliberate-break pin**: the existing scene pins in `scene-pins.txt` and the golden tests prove the default is unchanged, confirmed by changing the default to 1281 and seeing them fail, then reverting). Run red; implement the size parameter and the screen-anchored layout; green. **Built tests that change**: none (the constants stay).
- [x] T072 [P] [US11] Write failing tests in `CameraResizeTests.cs`: `Camera.Resize(oldArea, newArea)` keeps the world point at the center of the area at the center (sc.3); `Limit` and `ZoomAt` use the new map area (sc.2); at the minimum size the board is still visible; zoom about the mouse and `Tooltip` stay inside the window at 800x600. Run red; implement; green. **Built tests that change**: `CameraHoverTests` center constants come from the default size (unchanged values).
- [x] T073 [US11] Write failing tests in `tests/MarsTown.Game.Tests` for `--render ... --size WxH` (sc.5): the PNG has that size; no `--size` gives the same bytes as today (compare with an approved golden); a bad size (`0x0`, `abc`, over 8192) gives exit 2 and one line on standard error; same input gives identical PNGs. Run red; implement in `Program.cs`; green. Candidate images for the four sizes in plan.md, tests skipped by name until approved.
- [ ] T074 [US11] Write failing tests in `MapSessionTests`: `Resize(w, h)` holds a minimum of 640 by 480, adjusts the camera (T072), ignores a zero size (minimized), and `ToggleFullScreen` flips the mode and remembers the windowed size (the window object is a fake); the desk keeps its own layout. Run red; implement; wire `MapWindow` (`AllowUserResizing`, `ClientSizeChanged`, F11, high-DPI uses back buffer pixels). Walk quickstart step 9 and tick when done (no test possible without a display beyond the session logic).
- [x] T075 [US11] Re-run T046 limit tests at the four sizes; update `quickstart.md` step 9 with the real results; update `contracts/game-command.md` if the flag changed; run `pwsh tools/check.ps1`.
- [ ] T076 [US11] Developer acceptance of US11 (his). The guard (T070) counts the amended stories: US11 joins it.

### Full bars on hover only (FR-028, US9 sc.10; developer 2026-12-16)

- [x] T084 [US9] Write failing tests in `tests/MarsTown.Scene.Tests/Scenarios/Us9HoverLabelTests.cs` (`Sc10_...`): a building at progress 1 has no primitive of part `progress_bar`, `progress_fill` or `progress_text` at rest and has all three under `scene.WithHover(id)`; a building at 0.99 keeps them at rest (the pin that fails if the rule hides bars below 100 percent); the source scan of T053 also fails when a drawing writes `progress_fill` outside the one bar path. Run red.
- [x] T085 [US9] Implement: the bar path puts a full bar into the object's hover parts (`Scene.Labels`) instead of the body; green. **Built tests that change on purpose**: tests reading the bar of a done building at rest (`Us2ProgressTests` sc.3, `Us6SampleSheetTests`), named in the red run.
- [x] T086 [US9] The images with a 100 percent object (`progress`, `sample-sheet`, `cutaway`, `stale`, `tentative`, `three-specs` if they have one) are re-rendered in the same `<name>.hover.png` candidates as T062 (D6). (Numbered T081 to T083 in the first commits, renumbered when the layout move took T081 and T082.), so each is approved once.

T077 to T080 are held for follow-ups of the amendment (the desk's resizing once the desk's future is decided; the narrow-window ticker if the developer wants wrapping).

### Layout move, 2026-12-16 (developer decisions: first building row +2 in ty; colony center at (0, 2); offices +4 in tx)

The numbers: `Layout.BuildingFirstY` 6 to 8 (`BuildingFirstX` 3, `BuildingPitch` 3, `BuildingSize` 2 unchanged); `Layout.AlienSiteFirstY` 6 to 8 (declared as `= BuildingFirstY`; `AlienSiteFirstX` 15, pitch 5 unchanged); `Layout.WorkplaceTile`: audit office (0, 2) to (4, 2), review office (4, 2) to (8, 2); `Layout.ColonyCenterTile` (new in T060): (0, 2) directly, or (-2, 0) to (0, 2) if T060 is built first. Derived and not edited by hand: `BuildingTile`, `AlienSiteTile`, the farm depth (008, 3 x rows + 3), the beacon anchors over the offices (from `WorkplaceTile`), Scrooge's and Xavier's standing spots, Wright's tiles (farm, unchanged), the board bounds and the pan limits. Unchanged on purpose: data core (0, 0), house row (ty 0, pitch 2), farm (tx -6 to -3, top ty 4), alien sites' tx 15.

- [x] T081 [US10] The one Red-Green change of the layout constants (owned by Hodor 004; the other specs only wait for it). **Red**, in `tests/MarsTown.Scene.Tests/LayoutTests.cs`, every pin computed from the constants plus one literal each: `BuildingTile(i)` equals (`BuildingFirstX` + `BuildingPitch` x (i mod 4), `BuildingFirstY` + `BuildingPitch` x (i div 4)) for i 0 to 40 and the literal `BuildingTile(0)` is (3, 8), `BuildingTile(4)` is (3, 11); `AlienSiteTile(k)` is (`AlienSiteFirstX`, `AlienSiteFirstY` + `AlienSitePitch` x k), `AlienSiteFirstY` equals `BuildingFirstY` ("level with the first row"), and the literal `AlienSiteTile(0)` is (15, 8), `AlienSiteTile(5)` is (15, 33); `WorkplaceTile("audit-office")` is (4, 2) and `WorkplaceTile("review-office")` is (8, 2) (literal), and the second office's tx minus the first's equals 4 = two office widths; `ColonyCenterTile` is (0, 2) (literal) and its tx gap to the audit office is `WorkplaceTile(audit).X - (ColonyCenterTile.X + ColonyCenterSize)` = 2; the whitespace rule `BuildingFirstY - (WorkplaceTile(any).Y + WorkplaceSize) >= 4`; no footprint of the data core, 12 houses, the colony center, both offices, the farm for 0 to 40 buildings (`FarmDepth`, from 008) and 6 alien sites shares a tile with the buildings of 0 to 40; the beacon anchor over each office is still above that office's top corner (computed from `WorkplaceTile`); `FarmDepth(1)` is 6 and `FarmDepth(5)` is 9 if 008 T039 is built (else 008 T038's constant-computed tests carry it). **Built tests whose literals change here**: `LayoutTests` `Alien_site_k_stands_at_tile_15_6_plus_5k` (6, 11, 16, 31 become 8, 13, 18, 33 and the tuple's 6 becomes 8), `Buildings_go_in_colony_order_four_per_row_from_tile_3_6_with_pitch_three` (ty 6, 6, 6, 9, 12 become 8, 8, 8, 11, 14; rename to 3_8), the office tile theory from 014 T022, 004 T060's colony center tile; the red run names any other (pan-limit and `CameraHoverTests` use `BuildingTile(0)` and the board bounds, so they follow; re-run T068's limits). **Green**: edit `Layout.cs` (the constants and their summary comments, including the stale "spans ty 4 to 8" on `FarmTile`), nothing else in `src`; the approved-golden tests that now fail are skipped by name with the 2026-12-16 reason (T082), never the images edited. Run `tools/check.ps1`.
- [x] T082 [US10] **[MOCKUP waived: the developer said images need no approval to proceed, "Just do it"; he still sees them]** After T081: render candidates as new files `tests/MarsTown.Game.Tests/Golden/candidates/<name>.firstrow.png`, tests skipped by name until approved, for the images in this spec whose fixture has a feature building, an office or the colony center: `three-specs`, `tentative`, `progress`, `cutaway`, `stale`, `ticker` (all on the three-specs colony), `sample-sheet` (the sheet's captions sit below `BuildingTile(0..2)`; check it), and `farm` (008 T048 re-renders its own; one file is enough). Unchanged by T081: `empty` (no building, the farm stays 4 by 4; it changes only when T060 draws the colony center, which is T060's own candidate, now at (0, 2)) and the `desk-*` panel images (a panel, no map). The other specs' images are listed in their own tasks (005 T054, 009 T071, 012 T053, 014 T067, 006 T062). Check in the renders: the colony center's walls below the data core and its label, the four tiles of ground between the offices and the first row, the beacons over the offices, and the farm's new depth beside the buildings; report anything odd to the developer. Update `docs/style-guide/map.md` if the renders show a wording that is wrong.



### Status sync at launch, 2026-12-16 (developer decision: "Do the second one, run it in the game. New day and at launch.")

FR-015's one exception (003 FR-014). Only the launch path changes: `Program`, nothing in the session, the source or the drawing.

- [x] T087 [US1] **Red**: write failing tests in `tests/MarsTown.Game.Tests/LaunchSyncTests.cs` on a fixture repository whose store is available and whose spec has no status copy: `Program.Launch(folder, clock)` runs 003's `GameStatusSync` before the session first draws, so the first `Update` shows the building not stale (`status_synced` true) and the store holds the copy; on a folder that is not a git repository, or with an unreadable store, `Launch` throws nothing and the map draws; `--render` with the colony file inside that folder, `FolderSource.Colony` and `MapSession.ForFolder` plus `Update` write nothing to the store (no new event, the copy still missing). **Pinned**: break on purpose (drop the call in `Launch`, add one to the render path) and see each pin fail, then revert.
- [x] T088 [US1] Run T087; confirm red. Implement `Program.Launch` (sync, then the session and the desk) and have `Open` use it; green. Update `contracts/game-command.md` (the `<folder>` form runs the sync once; the render forms write only their PNG).

## Phase 13: Amendment 2026-12-18 - buildings per line, 8 views, rotate buttons, press handling (US12 to US14, FR-029 to FR-034)

Build before 005 Phase 12 and 012 Phase 13. Each red task is run and seen failing for the right reason before its code task.

### Buildings per line (US12)

- [x] T089 [US12] Red: in `tests/MarsTown.Scene.Tests/LayoutTests.cs` and a new `Scenarios/Us12ColumnsTests.cs`: N for 0, 6, 7, 8, 10 and 20 houses is 4, 4, 5, 6, 7, 14; `BuildingTile(i)` wraps at N; the first alien site's tx is 3N + 3; `FarmDepth` uses ceil(buildings / N); no objects overlap for 0 to 20 houses and 0 to 40 buildings.
- [x] T090 [US12] Implement in `Layout.cs` and its callers (`SceneBuilder`, `MapPlaces`, `FarmDrawing`, `AlienDrawing`, `SampleSheet`); green; existing pins with 6 houses or fewer stay unchanged, any other changed pin is named in the commit.

### Press handling (US14, FR-033, FR-034)

- [ ] T091 [US14] Diagnose the middle drag that needs a pause (run the game, log the button state and position per update and per input event); record the cause in plan.md. (Open: diagnosed from the code only, recorded in plan.md under Press handling; not reproduced or logged in the running game.)
- [x] T092 [US14] Red: tests in `tests/MarsTown.Game.Tests` for an input queue fed with events: press then an immediate move pans from the press point; press and release between two updates is one click at its position.
- [ ] T093 [US14] Implement the queue in `MapWindow` and `MapSession` for middle drag and left click; green; check by hand that the drag no longer needs a pause. (Built and tested in `InputQueue`; open only for the hand check in the window.)

### Views (US13)

- [x] T094 [US13] Red: `Us13RotationTests.cs`: view 0 gives the same primitives as `Pins/scene-pins.txt`; rotate right is clockwise on screen (a known tile's screen position); 8 steps return; ground spots turn with their objects; labels, figures and screen parts stay upright and in place.
- [x] T095 [US13] Implement the view parameter and the turned projection in `MarsTown.Scene`; green.
- [x] T096 [US13] Red: at each of the 8 views, the cutaway omits exactly the walls toward the viewer and nearer footprints are drawn over farther ones (farm and alien sites beside buildings included).
- [x] T097 [US13] Implement walls and draw order; green.
- [x] T098 [US13] Red: at each of the 8 views, hover and click name the object drawn under the mouse, and `Limit` and `ZoomAt` hold for the turned board.
- [x] T099 [US13] Implement in `Hover`, `Camera` and `MapSession`; green. (No change to `Hover` or `Camera` was needed: both read the drawn polygons.)

### Rotate buttons (US13, FR-032)

- [x] T100 [US13] Red: scene and session tests: two buttons lower right above the ticker at 1280x720 and 640x480, told apart by shape, hover state and tooltip, not map targets, inert with a dialog or the desk open, absent without `SceneOptions`; one click is one step; `--render --rotate` (bad value: exit 2).
- [x] T101 [US13] Implement the drawing, the session step, `MapWindow` wiring and `--rotate`; green.

### Docs, goldens, close

- [x] T102 Update `docs/style-guide/map.md` (buildings per line, site position, views, buttons, the roof number exception to hover only) and `contracts/game-command.md`; regenerate the HTML mirror.
- [x] T103 Render candidates (never edit an approved image): the eight views of one colony with an occupied building, the buttons, a colony with 10 houses; tests skipped by name.
- [x] T104 Rename "Amended Story 12" to "14" to "User Story" in spec.md, name the tests so the guard finds each scenario, set the count in `PolishTests` to 14.
- [x] T105 Run `tools/check.ps1`, `tools/tdd_check.ps1` and `py tools/complexity.py src/MarsTown.Scene src/MarsTown.Game`.
- [x] T106 Update spec History and `specs/README.md`.
- [ ] T107 STOP, owed to the developer: walk the rotation, the buttons and the drag in the window; accept US12 to US14.

## Phase 14: Amendment 2026-12-18 - progress bars on hover only (FR-028)

- [x] T108 [US9] Red: in `tests/MarsTown.Scene.Tests`, no `progress_bar` or `progress_text` at rest at 0, 50, 99 and 100 percent, and both under hover (US9 sc.10a); replace the tests that keep a bar at rest.
- [x] T109 [US9] Implement in `src/MarsTown.Scene/BuildingDrawing.cs`; green; check the sample sheet's hovered building still shows a bar.
- [x] T110 [US9] Update `docs/style-guide/map.md` and regenerate the HTML mirror; refresh the scene pins; the changed images were promoted (developer: "Otherwise, the renders look good"), only bar pixels and two sheet captions differing.
- [x] T111 Run `tools/check.ps1` and `tools/tdd_check.ps1`; update spec Status, History and `specs/README.md`.
- [x] T112 [US13] Red then green: the rotate buttons are drawn without the camera (`PrimitiveRenderer`) and stand 16 px from the right edge and the ticker (`RotateButtons`); `rotation-buttons.png` updated.

## Phase 15: Convergence

- [x] T113 [US13] Pin in `tests/MarsTown.Game.Tests/RotateClickTests.cs` that the rotate buttons do nothing and show no tooltip while the menu dialog is open; see it fail by removing the `MenuOpen` check on purpose, then revert, per FR-032 (partial)
- [x] T114 Correct the owed list in the spec Status and `specs/README.md`: the hover-*, size-*, *.firstrow, rotation-* and town-10-houses candidates were promoted to Golden/ (891c92c, 6f8aa33), per Hodor status rule (partial)
