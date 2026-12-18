# Implementation Plan: Building Visuals

**Branch**: not applicable (spec directory `specs/012-building-visuals`; no branch per spec) | **Date**: 2026-12-16 (re-scoped) | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/012-building-visuals/spec.md`

## Summary

Feature 004 already turns the colony JSON into a scene of primitives (`MarsTown.Scene`: `ColonyReader` to `ColonyView` and `FeatureView`, `SceneBuilder` to `Scene`) and draws it to golden images (`MarsTown.Game`). This plan extends that code with what 004 left out: the flat blueprint and the hologram, lit windows and the roof flag on a finished building (task tags were built and then removed on 2026-12-16, A5 and the Task tag removal section), survey stakes from the status line, the rule that a cutaway needs a roof, a minimum of one solid floor above 30 tasks, and a sprite pipeline. Every new drawing is a new part name on the same `Shapes` helper, so the sample sheet, the hover, the not-by-color-alone test and the golden images see it, and there is no second drawing path. Nothing here derives the stage, the progress or the status; they come from the colony model (003) and are only drawn. Built Red-Green throughout.

## Technical Context

**Language/Version**: C# 14 on .NET 10 (`net10.0`, as `Directory.Build.props`).

**Primary Dependencies**: none new. `MarsTown.Scene` has no MonoGame reference and keeps none. MonoGame 3.8.6.1 stays in `MarsTown.Game`, which draws sprites (US5 only).

**Storage**: N/A. Golden PNG files are test assets in `tests/MarsTown.Game.Tests/Golden/`; new ones go to `Golden/candidates/`.

**Testing**: xUnit. Scene tests (`tests/MarsTown.Scene.Tests/Scenarios/`) assert primitives by part name and carry nearly all the scenarios. Golden tests (`tests/MarsTown.Game.Tests/`) render through the hidden-window renderer 004 built.

**Target Platform**: Windows 10/11 desktop (constitution II).

**Project Type**: extension of two existing projects. No new project.

**Performance Goals**: none beyond a draw per frame; a finished or staked building adds at most about 30 primitives.

**Constraints**: shapes drawn by code, no asset files in the repo (004 FR-013); stage never told by color alone (004 FR-016, `NotByColorAloneTests`); the scene reads the model and never writes it; American spelling.

**Scale/Scope**: about 14 buildings on the map, up to 30 floors each.

## Constitution Check

| Principle | Check | Result |
|---|---|---|
| I. Gamified visualizer of building software | Shows each feature's stage, size and progress as the game's main picture | Pass |
| II. Windows desktop app in C# | C#/.NET 10; no other target | Pass |
| III. Red-Green TDD (non-negotiable) | Every code task is preceded by its failing test task and a "run, see red for the right reason" task (see "Red-Green order") | Pass |
| IV. Markdown is definitive | The look follows `docs/style-guide/buildings.md` and `map.md`, which already state the rules; the mockup covers the rest (research R3) | Pass |

Post-design re-check: pass. No new project; Complexity Tracking lists the one deliberate change to a 004 test.

## Why no `MarsTown.Visuals` library

The first plan put a `BuildingView`, a factory, a painter, a display list and a colony JSON reader in a new library. 004 now has the same layers: `ColonyReader` (tolerant JSON reader, with `stage`, `status`, counts, progress), `FeatureView` and `ColonyView` (the view), `SceneBuilder` (the painter) and `Primitive` records (the display list, engine-neutral), plus `PrimitiveRenderer` and golden tests. A second library would draw buildings twice or force 004's scene to call it, and the two would drift. Nothing here needs a separate library: the rules are small and use the view's fields directly. The only thing that could live apart is the sprite set (`ISpriteSet`, a folder lookup); it is also small and belongs next to the primitives it replaces, so it goes in `MarsTown.Scene/Sprites/`. Decision: no new library.

## Red-Green order (binding on tasks.md)

Every code task is preceded by its test task and a "run, see red for the right reason" step. A test that already passes because 004 built the behavior is written as a characterization test: it is shown to fail once by a deliberate temporary change, then the change is reverted (so it proves something). The existing goldens are never edited.

1. **Baseline**: confirm the 004 and 005 suites are green and record the golden files.
2. **US2 rounding rule** (the one missing height rule).
3. **US1 stages**: flat blueprint, hologram, roof flag and lit windows (task tags were built here, T011, and removed by the 2026-12-16 amendment).
4. **US3 stakes** from the status line.
5. **US4 cutaway rule**, then the real cutaway (amended 2026-12-16: no mockup gate; Phase 11 draws the back walls, see "Cutaway: back walls").
6. **US5 sprite pipeline** in `MarsTown.Scene` and `MarsTown.Game`.
7. **Golden candidates**: new scenes, and the changed existing ones, each waiting for the developer.
8. **Polish**: checks and links.

## Project Structure

### Documentation (this feature)

```text
specs/012-building-visuals/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   └── scene-extension.md
├── checklists/
│   └── requirements.md
└── tasks.md
```

### Source Code (repository root)

```text
src/MarsTown.Scene/
├── SceneBuilder.Buildings.cs      # changed: Floors minimum of 1; uses the stage and finish rules; roof/cutaway rule
├── SceneBuilder.Stages.cs         # new: blueprint overlay, hologram box (its task tags were removed 2026-12-16)
├── SceneBuilder.Finish.cs         # new: roof flag and lit windows of a finished building
├── SceneBuilder.Stakes.cs         # new: survey stakes and the blueprint grid from the status
├── Palette.cs                     # changed: stake, flag and window colors from the mockup
├── Primitives.cs                  # changed: SpritePrimitive (US5)
└── Sprites/                       # new (US5): SpriteKey, ISpriteSet, EmptySpriteSet, FolderSpriteSet
src/MarsTown.Game/
└── PrimitiveRenderer.cs           # changed (US5): draws a SpritePrimitive from a PNG, shapes if it cannot
tests/MarsTown.Scene.Tests/
├── FeatureFixture.cs              # new: one FeatureView builder for the new scenario tests
├── Scenarios/Us1StagesTests.cs, Us1FinishedTests.cs, Us2FloorRuleTests.cs,
│   Us3StakesTests.cs, Us4CutawayRuleTests.cs   # new
├── Sprites/                       # new (US5)
├── Fixtures/stages.json, height.json            # new fixtures for the golden candidates
tests/MarsTown.Game.Tests/
├── Golden/candidates/             # new candidate images (never edit Golden/*.png)
└── StagesGoldenTests.cs           # new: awaiting-approval golden tests
```

**Structure Decision**: extend `SceneBuilder` with partial files, as 004 already does for agents, presence and the farm. Keep `SceneBuilder.Buildings.cs` under the complexity limits by moving each new concern into its own partial file.

## Assumptions

- **A1**: The colony JSON fields are 003's, read by `ColonyReader` into `FeatureView` (`Stage`, `Status`, `TasksDone`, `TasksRemaining`, `PlaceholderHeight`, `Progress`, `TasksTentativeDone`). No reader change is needed.
- **A2**: A finished building is `TasksDone > 0`, `TasksRemaining == 0` and not `PlaceholderHeight`; tentative floors do not count.
- **A3**: Stage matters only for a feature with no tasks (`PlaceholderHeight`): `blueprint` is flat, anything else (including a missing stage) is the hologram box. With tasks the floors follow the counts (004 fixtures have `stage: solid` with no done tasks, so the counts win).
- **A4**: Stakes follow `Status` as given: `Planned` (and, if the developer accepts the recommendation, `In progress`) and not finished. `Status` is compared case-insensitively; `status_synced` plays no part (it only feeds the stale mark).
- **A5** (superseded 2026-12-16): Task tags show on a building with tasks and none done: tags `T1` and `T2` on the lowest two floors of the left wall, as `stages.png` shows. **Now**: no task tags are drawn; a building with tasks and none done is told from a plan-only building by its drawing: one outline floor per task (4 px each, up to 30) with a faint floor line at each boundary, under an outline `roof`, and the task count in the label; a plan-only feature is the low `floor_hologram` box of one floor with no lines and no count.
- **A6**: Colors for stakes, flag, windows and tags come from the approved mockup (`Stages.dc.html`: stake `#ffcf3d`/`#ff9a3d`, hologram `#5cc8ff`, done `#5dd6a2`, window `#ffe27a`), in `Palette.cs`, never the only difference.
- **A7**: The sprite set is chosen by the caller; the game reads a folder passed on the command line (`--sprites <folder>`). No sprite files are committed; tests use a temporary folder with a generated PNG.
- **A8**: Golden images: no file in `Golden/` is edited; changed renders go to `Golden/candidates/` and their golden tests are marked as awaiting approval (spec question; recommendation accepted in the tasks).

## Lot and inset (US6, added 2026-12-16)

Developer request: the feature buildings are 2 by 2 and go all the way to the edge; he does not want that. Spec 012 owns the drawing of a feature building (floors, stage, roof, stakes, cutaway, sprites), so it owns the amendment; 004 owns the map object's footprint (`Layout.BuildingSize` = 2, `MapObject` size) and stays as it is, because the tile area, the layout and every clearance stay the same.

- **Geometry** (D1): `Layout.BuildingInset` = 1/4 tile. The lot is `Shapes.Diamond(tile, 2, 0)`; the body's ground diamond is the same diamond with corners at `tile + 0.25` and `tile + 1.75` (1.5 by 1.5 tiles). In whole pixels on the 64 by 32 tile, one quarter tile is 16 px along x and 8 px along y at the left and right corners and 8 px down at the top, so the math stays integer through a quarter-tile fixed-point `ProjectQuarter` (no float, byte-stable images).
- **Drawing**: a `lot` polygon is the first primitive of the object (D2); every body drawing (floors, lines, roof, cutaway in `BuildingDrawing.cs`; blueprint, grid, hologram in `StageDrawing.cs`; flag and windows in `FinishDrawing.cs`; sprite bounds in `Sprites/SpriteDrawing.cs`) takes its diamond from one helper, so nothing uses `BuildingSize` for the body. Stakes use the lot (D4). Heights are unchanged (4 px per floor, cap 30).
- **Hit and hover** (D3): the lot is a polygon of kind `building` of the same object, so `Hover.At` (topmost polygon wins) and the building hit need no new rule; the agent spot is the lot center, `MapPlaces.BuildingSpot` unchanged. (Amended 2026-12-18: the center is the spot of a lone agent only, 005 FR-025.)
- **Not changed**: the tile, `BuildingTile`, pitch, the 1-tile gaps, `AgentDrawing`'s object footprint, `FindingsDrawing` anchors (they use the lot's tile and size), the farm depth (008 US5), offices, colony center, houses and alien sites. The insets only add clearance. Specs 005, 006 and 014 and 004's and 008's own text restate "2 x 2" as the object footprint and stay true; they are not edited.
- **Risk**: another builder is changing drawing files of 004 (hover bars) and 008 (farm depth) at the same time; Phase 9 starts after merging main.

### Images that change (candidates only; never edit an approved golden)

Every image that draws a feature building. Approved goldens, each replaced by a candidate in `tests/MarsTown.Game.Tests/Golden/candidates/` (the existing 012 candidates are re-rendered, the others are new): `three-specs`, `tentative`, `progress`, `cutaway`, `stale`, `ticker`, `sample-sheet`, `presence`, `farm`. New 012 candidates re-rendered: `stages`, `height`, `sprites`. To check by running, because the fixtures decide: the `alien-*` images, the `desk-*` images, `wrights-*` and `workplaces-*` candidates (they change only if their fixture holds a feature building). Unchanged: `empty` and any image with no feature building. Mockup boards under `docs/mockups/` are history and are not redrawn.

## Task tag removal (added 2026-12-16)

Developer: "Make an amendment to remove that micro-feature." The micro-feature is the task tags T1 and T2 (FR-015, US1 sc.3, research R11, `StageDrawing.TaskTags`, called from `BuildingDrawing.BuildingBody`). The change is a deletion: no new drawing, no new part, no data change (`FeatureView` is unchanged, the model never carried tag data).

- **What distinguishes a task-bearing feature now**: one outline floor per task (4 px each, up to 30) with a faint floor line at each boundary, under an outline `roof`, and the task count in the label; a plan-only feature is the low `floor_hologram` box of one floor with no lines and no count. With one task the two bodies are the same shape and only the label's task count differs (spec Edge Cases); two or more tasks differ in height and floor lines, which is what `NotByColorAloneTests` style signatures can see.
- **Red-Green order**: after the inset tasks (Phase 9, T037 to T052), which also rewrite `StageDrawing.cs`: T054 test that no `task_tag` part or `T1`/`T2` text is ever drawn (red while the tags exist), T055 see it red, T056 characterization of the new distinction, T057 delete `TaskTags` and its call, T058 refresh pins, T059 candidates, T060 to T062 checks and the developer's approval.
- **Images that change** (candidates only; never edit an approved golden): the fixtures with a building that has tasks and none done are `progress.json` (001-none-done, 0 of 10), `cutaway.json` (003-colony-model, 0 of 8) and `stages.json` (004-tasks, 0 of 8). Approved goldens in `tests/MarsTown.Game.Tests/Golden/` that render them: `progress`, `cutaway`, `hover-overlap` (renders `cutaway.json`), `stages` and `sprites` (renders `stages.json` with sprites). Unchanged: `height`, `tentative`, `presence`, `stale`, `three-specs`, `ticker`, `sample-sheet`, `empty`, the `alien-*`, `desk-*`, `farm-*`, `sleeping-*`, `wrights-*` and `workplaces-*` images, and every `size-*` and other `hover-*` image, because none of their fixtures has a feature with tasks and none done (check by running the golden tests after T057 and list the failures; the list here is derived from the fixtures). These five are also on the inset change list (Phase 9), so each gets one candidate file per name, rendered once with both changes if the inset is built first. The mockup board `stages.png` is history and is not redrawn.

## Complexity Tracking

| Deviation | Why | Simpler option rejected |
|---|---|---|
| One assertion of 004's `Us1ColonyTests` sc.1 (three Draft blueprints at placeholder height) changes, because a blueprint is now flat | The approved mockup and the style guide show a flat blueprint; 004 drew one low box for every feature without tasks | Keep the low box for blueprints: contradicts the approved mockup and the stages the vision names |
| Many approved goldens' tests wait on candidates | Their fixtures contain Planned or finished features, which now get stakes, a flag and windows | Edit the fixtures to avoid triggers: impossible for the finished and blueprint fixtures, and hides the change from the developer |
| A sprite pipeline appears in a project that has "no asset files" (004 FR-013) | The vision names it; the pipeline reads files only from a folder the developer gives and the repo still has none | Leave sprites out: drops US5 |

## Cutaway: back walls (added 2026-12-16; US4 sc.3 to sc.7, FR-021, FR-022, SC-012, research R14)

Developer: "I think there is a bug where the cutaway cuts away the back walls, not the front walls." The cutaway is a drawing rule, not new data: no `FeatureView`, JSON or `Layout` change.

- **Code today** (checked): `BuildingDrawing.DrawFloors` draws the front walls with `Walls(...)` then `Roof(...)` replaces only the roof with the dashed `cutaway` diamond; `AgentDrawing.House(open)` keeps `Walls("wall")` and the door and raises `house_floor` to the eaves; `WorkplaceDrawing.Office(occupied)` keeps the walls; `ColonyCenterDrawing` already draws only back walls, the plaza floor and the dashed line (conforms; one characterization test).
- **Change**: a `CutawayDrawing` partial of `BuildingDrawing` (if the complexity limit needs it) draws `cutaway_floor`, the back walls per floor kind, the back floor lines and the `cutaway`, using one `Shapes.BackWalls` helper (the far faces of the body diamond; for the hexagon office the three far faces). `FinishDrawing` puts windows and the flag on the back. `AgentDrawing.House` and `WorkplaceDrawing.Office` call the same helper. The body diamond is whatever the building uses at that point (the inset diamond after Phase 9).
- **Geometry**: diamond points are `[0]` top, `[1]` right, `[2]` bottom, `[3]` left. Front walls (not drawn when open): `[3]-[2]` and `[2]-[1]`. Back walls (drawn when open): `[3]-[0]` and `[0]-[1]`, from ground to the building's height, shaded 70 percent of the outer wall colors (SUPERSEDED 2026-12-16 by FR-023, R15: the interior palette, not a shade of the outside). Hexagon office points `k = 0..5` go right, lower right, lower left, left, upper left, upper right: front faces `k = 0..2`, back faces `k = 3..5`.
- **Unchanged**: heights (4 px per floor, cap 30), the lot, label, bar, stale mark, stakes, finding and beacon anchors, the agent spot, `Hover.At` rules (the hit area loses only the empty front airspace), the sprite keys, the stage rule (no cutaway on a blueprint or hologram), and the draw order (the figure after the building).
- **Red-Green order**: Phase 11 of tasks.md: T063 mockup board (not awaited), T064 to T066 failing tests, T067 stubs and red, T068 helper, T069 building, T070 finish, T071 house, T072 office, T073 colony center check, T074 sprite check, T075 refresh pins, T076 candidates, T077 golden list, T078 to T080 checks and the developer's approval.

### Images that change (candidates only; never edit an approved golden)

Derived from the fixtures: the images whose scene has an agent inside a roofed body (a feature building with tasks, a house with a sleeper, an occupied office). Eleven names: `cutaway` (`cutaway.json`: Hodor at 002-colony-store), `hover-overlap` (the same fixture), `presence`, `hover-agent` and `hover-colony-center` (`presence.json`: Hodor and Scrooge in buildings, Wright asleep in his house), `sample-sheet` (Hodor at the cutaway sample building), `sleeping-one` and `sleeping-arrival-inside` (a sleeper in an open house; `sleeping-one` also Floyd in building 001-alpha), `workplaces-at-work` (Scrooge in a building, Xavier at the hexagon office), `workplaces-fallback` (Scrooge at the audit office) and `workplaces-findings` (its existing candidate `workplaces-findings.firstrow.png` is re-rendered). Several of these names may already be candidates from the inset, tag or first-row phases: one candidate file per name, rendered once with every change. Unchanged (nobody inside a roofed body, or no roof): `three-specs`, `hover-building`, `hover-house`, `hover-data-core`, `hover-farm`, `size-*`, `ticker`, `stale`, `tentative`, `progress`, `height`, `stages`, `sprites`, `empty`, `alien-*`, `farm*`, `wrights-*`, `desk-*`, `sleeping-arrival-walking`, `workplaces-idle`; T077 checks this by running the golden tests. The mockup boards (`agents.png`, `sleeping.png` with its closed-front-wall open house, `workplaces.png`) are history and are not redrawn; `cutaway.png` shows the new look.

## Roof number (amendment 2026-12-18, US7, FR-024, FR-025)

Built after 004 Phase 13 and 005 Phase 12.

- **Drawing**: in `BuildingDrawing`, after the roof and only when the roof is drawn: a light panel polygon (`roof_panel`) and the number as dark cells of the 5x7 font (`roof_number`), each cell a quad in ground coordinates on the roof plane, so it foreshortens and turns with the view. These are not label parts (004 FR-022's test does not name them). The panel sits at the roof's height, whatever the floor count. The finished building's flag is drawn over the panel and placed so the number stays readable.
- **Images**: every golden with a roofed, unoccupied building changes: new candidates only.
- **Open**: (1) a building drawn by a sprite (012 US5): suggested: no number. (2) a spec directory with no number: suggested: no panel.
- **Constitution check**: pass.
