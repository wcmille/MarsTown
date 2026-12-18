# Research: Building Visuals

Items marked QUESTION need the developer; each has a recommendation (also in spec.md Open Questions). Everything else is decided here.

## R0 Audit against what 004 and 005 built (2026-12-16)

Read-only check of `src/MarsTown.Scene` (`SceneBuilder.Buildings.cs`, `SceneBuilder.cs`, `Palette.cs`, `Primitives.cs`, `Shapes.cs`, `ColonyReader.cs`, `ColonyView.cs`, `Presence/`), the tests in `tests/MarsTown.Scene.Tests` and `tests/MarsTown.Game.Tests`, and the approved goldens. Findings: `FeatureView.Stage` and `Status` are read and never used by any drawing code (`grep` finds no use in `src/MarsTown.Scene`); there is no stake, flag, window, sprite or blueprint code anywhere.

| 012 item | Result | Evidence |
|---|---|---|
| FR-001 stages without color | PARTLY | Solid and outline floors exist (`DrawFloors`, `NotByColorAloneTests`); blueprint, hologram, tags, finished look are not drawn; stage unused |
| FR-002 height, cap, solid and wire split | BUILT except min 1 | `Floors(done, remaining)`; `Us2ProgressTests` sc.1, sc.4 (`..._scaled_and_rounded_down`); no `max(1, ...)`: 1 of 40 gives 0 solid floors |
| FR-003 placeholder height | BUILT (blueprint should be flat) | `floor_placeholder`; `Us2ProgressTests` sc.2, `Us1ColonyTests` sc.1 |
| FR-004 faint line per floor | BUILT (boundary lines) | `Us2ProgressTests.Sc1_each_floor_but_the_top_has_a_faint_line_on_both_walls`: 9 per wall for 10 floors |
| FR-005 progress from the model | BUILT | `ProgressBar`; `The_bar_draws_the_progress_from_the_model_even_when_it_disagrees_with_the_counts` |
| FR-006, FR-007 stakes, status | NOT BUILT | `Status` unused |
| FR-008 cutaway | PARTLY (amended 2026-12-16, R14: the placeholder is a bug; back walls NOT BUILT) | `Roof(...)` draws `cutaway` for every building with an agent, even at the placeholder; `Us3CutawayTests` sc.1, sc.2; 005 `PresenceOccupied`; no stage rule, placeholder art only |
| FR-009 label | BUILT | `Us1ColonyTests` sc.1, repeated labels, shortened labels |
| FR-010 sprites | NOT BUILT | no sprite code; `PolishTests` forbids asset files in the projects |
| FR-011 render to image | BUILT | `GoldenTests` (twice-identical PNG, `--render`), `PrimitiveRenderer` |
| FR-012 redraw, deletion | BUILT (status change needs FR-006) | scene is a pure function (`Us1ColonyTests` sc.3); `MapSessionTests` rebuild every 2 s and on focus |
| FR-013 cap and true count | BUILT | `Us2ProgressTests` sc.4 |
| FR-014 flag on finished | NOT BUILT | `progress.json` 10 of 10 draws a full bar only |
| US1 sc.1 to sc.3 | NOT BUILT / PARTLY | no flat blueprint; hologram is a dashed box; annotated hologram = outline floors without tags |
| US1 sc.4 | BUILT | `Us2ProgressTests`, golden `progress.png` |
| US1 sc.5 to sc.7 | NOT BUILT | no flag |
| US2 sc.1 to sc.6 | BUILT | `Us2ProgressTests` (sc.5 by the pure function); "10 faint lines" is 9 boundary lines (DECIDED, spec) |
| US2 sc.7 exactly 30 | PARTLY | code is right (`total <= FloorCap`), no boundary test |
| US3 all | NOT BUILT | |
| US4 sc.1 | BUILT, with placeholder art | `Us3CutawayTests` sc.1 |
| US4 sc.2, sc.3 | BUILT | `Us3CutawayTests` sc.2, `PresenceSceneTests` |
| US4 sc.4 | NOT BUILT | the placeholder cutaway is drawn at every stage |
| US5 all | NOT BUILT | |
| SC-001 | NOT BUILT | needs the stages image |
| SC-002, SC-003 | BUILT except min 1 | as FR-002 |
| SC-004 | NOT BUILT | |
| SC-005 | PARTLY | as FR-008 |
| SC-006 | PARTLY | goldens `progress`, `cutaway`, `tentative` cover floor lines, cap, placeholder cutaway |
| SC-007 | NOT BUILT | |

Also found: the planned `MarsTown.Visuals` library duplicates `ColonyReader` (it read 003's JSON a second time), `FeatureView`, `SceneBuilder` and `Primitive`; and its assumption that 004 draws "a placeholder" that 012 replaces no longer fits: 004 draws the whole building.

## R1 No new library (decided)

See plan.md. The scene is already engine-neutral (`MarsTown.Scene` has no MonoGame reference), the primitives are the display list, and the tests are fast scene tests. A second library would be a second drawing path (FR-016).

## R2 Golden images (decided, with one QUESTION)

004 proved byte-stable PNG rendering on a hidden window (`HeadlessRenderSpikeTests`) and has the candidate mechanism: a golden test is marked `[Fact(Skip = "awaiting developer approval of the candidate image in Golden/candidates/<name>.png")]` until the developer moves the image up into `Golden/`. This feature uses it.

**Effect of the new drawing on the existing approved images** (derived from the fixtures: `Fixtures/*.json`): a feature whose status is Planned or In progress and which is not finished gets stakes; a blueprint is flat; a 10 of 10 or 12 of 12 feature gets a flag and windows; a feature with tasks and none done gets tags.

| Golden | Fixture | Changes? | Why |
|---|---|---|---|
| `three-specs.png`, `ticker.png` | `three-specs.json` (3 Draft blueprints) | yes | flat blueprints |
| `progress.png` | `progress.json` (Planned, 0/10, 4/6, 10/10, 10/30) | yes | stakes, tags (removed 2026-12-16, R13), flag, windows |
| `cutaway.png` | `cutaway.json` (Built 12/12; Planned 22/14 and 0/8) | yes | flag, windows, stakes, tags (removed 2026-12-16, R13) |
| `tentative.png` | `tentative.json` (Planned) | yes | stakes |
| `presence.png` | `presence.json` (Planned) | yes | stakes |
| `stale.png` | `stale.json` (Built 12/12, Planned 22/14) | yes | flag, windows, stakes |
| `sample-sheet.png` | `SampleSheet.cs` | to check | depends on its features' status |
| `empty.png`, `desk-*.png` | no buildings | expected no | a task confirms by running them |
| `candidates/farm.png` (008, waiting) | map with farm | yes | has to be re-rendered |

Recommendation (QUESTION in spec): keep every approved file as is; render the new scene into `Golden/candidates/<name>.png` and mark that golden test as awaiting approval; the developer approves each image individually. Until then the approved image is the last accepted picture and the skipped test says why. New images (`stages`, `height`, `stakes`, `roof-cutaway` when its mockup exists, `sprites`) are candidates from the start.

## R3 Mockup coverage

`docs/mockups/2026-12-16/` (approved by the developer; approval covers the concept and layout, not golden images).

Covered by `stages.png` and `Stages.dc.html`:
- flat dashed blueprint (Draft), blueprint with grid and four corner stakes (Planned);
- the low hologram box (one outline floor, plain cyan edge), with stakes when Planned;
- the annotated hologram: outline floors, faint line per task, task tags T1 and T2 on the wall (the tags were removed from the game on 2026-12-16, R13; the board is not redrawn);
- in progress: solid floors, outline above, stakes still there;
- done: lit windows, a roof flag, no stakes;
- height examples 5/2, 12/12, 30 and 40/12 (the 30-floor cap line and the 10/20/30 floor ticks in the mockup are annotations, not game elements).

Covered by `agents.png`: an agent working inside a partly built building whose top is open (outline), with the label, the bar and the stakes; this is the placeholder cutaway's look on an unfinished building.

NOT covered, needs a new approved mockup before it is built:
- the real roof cutaway of a finished or solid building (how the roof opens, what shows inside) (2026-12-16: decided without waiting, R14; a board `Cutaway.dc.html` is made optimistically, T063);
- a hologram or blueprint with an agent standing in or on it (the scene may show the figure, but the mockup has none);
- the sprite art itself (the pipeline needs none; real sprites need their own approval);
- the stage pictures with sprites (the `sprites` golden uses a generated test PNG, not art).

The 004 mockup gate used `[MOCKUP]` on tasks; here a task marked **[MOCKUP NEW]** stops until the developer supplies and approves a mockup.

## R4 Stage drawings (decided)

- Blueprint (stage `blueprint`, no tasks): a flat diamond on the ground, dashed edge, no fill beyond a dark tint, no walls, no roof, no floor lines. Planned adds a grid of faint lines (3 by 3 cells) and stakes. Distinguishable from Draft by the grid and the stakes (shape), not the color.
- Hologram (no tasks, stage not `blueprint`): one outline floor, plain edge, roof outline, no floor lines. Replaces 004's dashed `floor_placeholder`.
- Annotated hologram (tasks, none done): 004's outline floors and faint lines, plus task tags `T1` and `T2` (box with text) on the left wall at the lowest two floors. **Amended 2026-12-16: the tags are removed (R13); the annotated hologram is the outline floors and faint lines alone.**
- Solid (some done): 004's solid and outline floors, unchanged.
- Finished: solid floors, no outline, lit windows (two on each visible wall, small yellow rectangles) and a roof flag (pole and triangle), no stakes.
- Colors come from the mockup and are an extra layer; `NotByColorAloneTests` style signature tests prove the six pictures differ with colors ignored.

## R5 Height rule remainder (decided)

004 has the 30-floor cap and `solid = floor(30 x done / total)` above 30. The developer's rule (`docs/mockups/README.md`, `docs/style-guide/buildings.md`) adds: at least 1 solid floor once a task is done, at most 29 until every task is done. The 29 comes from the rounding down already; the 1 is missing. The same minimum applies to the tentative end in `Floors(done, tentativeDone, remaining)`: the tentative part shows at least 1 floor when `tentativeDone > done` (otherwise a reported task would be invisible above 30 tasks). Existing goldens are unaffected (their only above-30 case, 10 of 40, gives 7).

## R6 Finished, stakes and flag (decided, with one QUESTION)

- Finished = `done > 0`, `remaining == 0`, not placeholder. Tentative floors do not count; a feature whose every remaining task is tentative has no flag (004 T043 keeps its dashed roof).
- Stakes iff the status clears the spec and the feature is not finished. A Planned spec with no plan has stakes and the blueprint grid. Status is read as given (FR-007): case-insensitive compare, no validation, `status_synced` ignored.
- QUESTION: In progress. Recommendation: cleared. See spec.

## R7 Cutaway (decided; the placeholder part SUPERSEDED 2026-12-16 by R14)

- 004's `Roof()` draws the dashed orange `cutaway` outline in place of the roof for any building with an agent. Change: only when the building has a roof, meaning it has tasks (annotated hologram or solid). For a blueprint or hologram the agent is drawn and no `cutaway` part exists; the hologram keeps its outline top.
- This also fixes the wording tension P4 of the first plan: SC-005 says cutaway iff an agent is inside on a building that has a roof (spec updated).
- QUESTION (SUPERSEDED 2026-12-16 by R14): the real drawing needs a mockup (R3). Recommendation was to keep the placeholder until then; the developer called it a bug, so it is replaced now.

## R8 Sprite pipeline (decided; granularity moved from the first plan)

- A sprite replaces the shapes of one part: keys `Blueprint`, `Hologram`, `SolidFloor`, `OutlineFloor`, `Roof`, `Cutaway`, `RoofFlag`, `Window`, `Stakes`. `ISpriteSet.TryGet(key)` returns a reference or nothing; the builder emits a `SpritePrimitive` for the part when found, else its shapes. A floor sprite repeats once per floor.
- `FolderSpriteSet` maps `<key>.png` in a folder by file existence and PNG signature only; decoding and drawing belong to `MarsTown.Game` (`PrimitiveRenderer`), so `MarsTown.Scene` keeps no image code.
- 004's `PolishTests` (no asset files in the projects, FR-013) stays true: sprites live in a folder the developer names with `--sprites`, never in the repo; the test PNG is generated at run time.
- Alternatives: one atlas sheet with a data file (later, if art needs it).

## R9 Redraw and deletion (decided: nothing to build)

The scene is rebuilt from the model (004 FR-001, `MapSession`). Records give equal scenes for equal input. The new elements are functions of the same `FeatureView`, so a changed status or count changes the primitives; tests assert it.

## R10 Fixture stage consistency (decided)

Some 004 fixtures say `stage: solid` with 0 tasks done. Because the floors follow the counts and the stage matters only for features without tasks (plan A3), those fixtures need no edit and keep their meaning. The new fixtures use stages as 003 writes them (`StageOf`: tasks with a done task is `solid`, tasks with none done `annotated-hologram`, a plan `hologram`, else `blueprint`).

## R11 Task tags (QUESTION, small; SUPERSEDED 2026-12-16 by R13: the tags are removed)

`stages.png` shows tags T1 and T2 only, on the lowest two floors of an 8-floor building. Recommendation: draw exactly those two (one tag per task up to two). If the developer wants a tag per task, say so; the tests are one line to change.

## R12 Lot and inset (decided, 2026-12-16; US6)

- **Need**: the developer sees 2 by 2 buildings fill their whole tile area and wants them off the edge. Cause (code): `BuildingDrawing`, `StageDrawing`, `FinishDrawing` and `SpriteDrawing` all call `Shapes.Diamond(tile, Layout.BuildingSize, lift)`, the full footprint, for the body; the layout has a 1-tile gap between footprints (pitch 3, size 2), so neighbors read as one block.
- **Margin**: 1/4 tile (16 px by 8 px at the sides). With the gap this leaves 1.5 tiles between two bodies, enough to read each as a separate building at zoom 0.5 to 2, while the body (1.5 by 1.5) keeps room for floor lines, windows and (when built) tags (two per wall; removed 2026-12-16, R13). 1/8 tile (8 by 4 px) is under the tag size and vanishes at zoom 0.5; 1/2 tile leaves a 1 by 1 body, too small.
- **Lot drawn**: yes, a ground-tone `lot` polygon of the 2 by 2. Without it the margin is not visible and stakes and hover have nothing to sit on.
- **Hit area**: the whole lot and the body; the lot is part of the same object and the hover rule already takes the topmost polygon of the object. A body-only hit leaves a dead strip beside the walls.
- **Unchanged**: object footprint (2 by 2 in `MapObject`), agent spot, label anchors, findings and beacon anchors, farm and alien clearances, floor and height rules. (Amended 2026-12-18: the agent spot holds for a lone agent only, 005 FR-025.)
- **Image impact**: see plan.md "Images that change".
- **Alternatives rejected**: shrinking `Layout.BuildingSize` to 1 (moves the layout, breaks every clearance and 004, 005, 006, 008, 009 and 014 coordinates); increasing the pitch (the same, and the farm and aliens move); insetting inside `Shapes.Diamond` (would inset the lot, the stakes and every other user of the helper).

## R13 Task tags removed (decided, 2026-12-16)

- **Need**: the developer said "Make an amendment to remove that micro-feature" about the task tags T1 and T2 (R11, FR-015, US1 sc.3, `StageDrawing.TaskTags`). R11 and the DECIDED tag line in the spec are kept as history and marked superseded.
- **What still distinguishes a feature with tasks and none done from a plan-only one** (checked in `BuildingDrawing.BuildingBody`, `Floors`, `Height`, `TaskCount`): one outline floor per task (4 px each, up to 30) with a faint floor line at each boundary, under an outline `roof`, and the task count in the label; a plan-only feature is the low `floor_hologram` box of one floor with no lines and no count. Plan-only has `PlaceholderHeight` and so `floors.Solid + Tentative + Outline == 0`, which draws `HologramBox` at `PlaceholderFloors` (1 floor, 4 px); a feature with tasks draws `DrawFloors` at its task count. Both have a progress bar (0 percent).
- **Weak case**: exactly one task. Height is 1 floor either way, `floor_line` needs two floors, the colors and fill are the same (`Palette.Hologram`, outline), so the bodies match shape for shape and only the label ("1 task") differs. Recorded as an edge case; no mark is added (the developer asked for removal, not a replacement). Two or more tasks differ by height and lines without color.
- **Code to remove** (a later task, not this amendment): `StageDrawing.TaskTags`, its `TagCount` constant and the call in `BuildingBody`; `using System.Globalization` in `StageDrawing.cs` if nothing else uses it. The tags used `Palette.LabelBox` and `Palette.Hologram`, so no palette entry goes. No `SpriteKey` covers tags, so the sprite pipeline is untouched. `FeatureView` and the colony JSON never carried tag data.
- **Tests to change**: `Us1TagsTests.cs` (T007) asserted the tags; it becomes the test that no tag is ever drawn. Any pin that counted primitives of a tasks-none-done building is re-taken.
- **Images that change**: see plan.md "Task tag removal": `progress`, `cutaway`, `hover-overlap`, `stages`, `sprites`; candidates only.
- **Alternatives rejected**: keep one tag per task (a different feature, not a removal); replace the tags by a mark (not asked).

## R15 Interior look: not a shade of the outside (decided, 2026-12-16; FR-023, SC-013)

- **Need**: the developer: "Interior walls should look different than exterior walls." R14 drew the back walls as 70 percent of the outer wall colors (`Palette.Interior(Rgba)`), so a blue exterior gave a dark blue interior: the same wall from behind, and it varies with the stage color.
- **Design**: one interior palette, independent of stage: `Palette.InteriorPanelLeft` #D8C4A0 (left-back face), `Palette.InteriorPanelRight` #C4B08C (right-back face), `Palette.InteriorEdge` #6B5A40 (edge, and floor lines at alpha 0x66); a baseboard `Palette.InteriorBaseboard` #5A4632 4 px tall along the floor and a trim `Palette.InteriorTrim` #F3EAD6 2 px tall along the top, parts `back_baseboard` and `back_trim`, one of each per back face. The pale warm panel is the opposite of the exterior blues, roses and grays on every stage and has the lightness of a lit room against the dark map. Baseboard and trim are the two cues that say interior by shape, so the look also reads in grayscale (checked on the board).
- **Floor kinds**: solid filled, tentative dashed, outline outline-only (edge `InteriorTrim`, no fill); the stage is still read from the floor kind, the height and the dashes, not from the wall hue. Floor lines keep their rule, in `InteriorEdge` at alpha 0x66 (white at 0x55 vanishes on a pale panel). Windows keep #FFE27A, outlined in `InteriorEdge`.
- **All buildings**: `Shapes.BackWalls` (R14) takes the colors from the palette and draws the strips, so feature buildings, houses, box offices and hexagon offices (the middle face takes the left color) get it through one code path (FR-016). The colony center draws its own two 18 px back walls from `Plaza` shades; they change to the same panel colors, baseboard and trim (one call), the plaza floor and dashed line stay.
- **Rejected**: panel seams or vertical lines (1 px detail that the lot, the floor lines and the figure make busy; optional later); one flat color for both faces (the two faces would merge at the corner); a per-stage interior tint (coupling the interior to the stage color is what the developer rejected); a gray interior (reads as the colony center plaza and the offices' gray).
- **Images that change**: the same eleven names as R14; no image drops out and none is added.

## R14 Cutaway: back walls, not front walls (decided, 2026-12-16; US4 sc.3 to sc.7, FR-021, FR-022)

- **Need**: the developer: "I think there is a bug where the cutaway cuts away the back walls, not the front walls." Confirmed in the code. `BuildingDrawing.Roof` draws only the dashed `cutaway` diamond in place of the `roof`, after `DrawFloors` has drawn `o.Body.Walls(...)`, which draws the two walls on the +tx and +ty side (`low[3]-low[2]` and `low[2]-low[1]`: the left-front and right-front faces, nearest the viewer). The agent stands at the lot's center behind them. The two far walls (`low[3]-low[0]`, `low[0]-low[1]`) are never drawn. `AgentDrawing.House` (open) keeps `Walls("wall")` and the door, with a `house_floor` raised to the eaves; `WorkplaceDrawing.Office` (occupied) keeps `BoxWalls` or `HexagonWalls`. `ColonyCenterDrawing` draws the plaza, two `back_wall` polygons (18 px, `[floor[3], floor[0], ...]` and `[floor[0], floor[1], ...]`, the far faces), the desk and the dashed line when occupied, and never a front wall: it conforms and stays.
- **Rule**: an occupied roofed body draws the back walls (inner faces, 70 percent shade (SUPERSEDED 2026-12-16 by FR-023, R15: the interior palette, not a shade of the outside)), the interior floor, the faint floor lines on the back walls and the dashed amber line on top; no front wall, no roof. Same for houses (floor at ground level, no door), the box office (two back walls) and the hexagon office (three far faces, polygon points 3 to 5).
- **Parts**: `back_wall` (one name for every type, as the colony center already uses), `cutaway_floor` (building), `house_floor` (now at ground level) and `office_floor` (new, office); `cutaway` keeps its name and shape (so SC-005 and `Us3CutawayTests` stay true); the front-wall parts `floor_solid`, `floor_tentative`, `floor_outline`, `wall`, `office_wall`, `roof` and `office_roof` are not drawn while open.
- **Floors**: the back walls carry the floor kinds (solid filled, tentative dashed, outline outline-only, the 30-floor scaling) and the floor lines, so the height and progress remain readable with an agent inside. The top face between solid and outline floors is not drawn (it is not visible from inside).
- **Windows and flag**: the lit windows move to the back walls; the roof flag moves to the back top corner (the roof it stood on is open). Stakes are on the lot corners, outside the body, and are unaffected.
- **Draw order of the figure**: unchanged. The figure and its shadow are separate objects after the building (004), the lot's center is on the floor, and no front wall exists to cover it; so no two-layer draw (back part, figure, front part) is needed. A low front curb would need it, which is one reason to cut the front walls completely.
- **Lot, hover, label, bar**: the lot polygon is still first; label, bar, stale mark, finding and beacon tags are placed from the building's height (unchanged); hover and click still hit the lot, the floor and the back walls. The open air where the front walls stood no longer names the building. **Not asked**: whether it should still count; recommendation: no (it is empty air, and the lot already makes a generous target), changeable by drawing an invisible hit polygon.
- **Stages**: blueprint and hologram have no roof and no cutaway (US4 sc.1, sc.7, unchanged); the annotated hologram and solid stages, finished or not, cut away.
- **Sprites**: no new `SpriteKey`; `Cutaway` replaces the dashed line; back walls are shapes.
- **Images that change**: see plan.md "Cutaway: back walls": eleven names.
- **Alternatives rejected**: lowering the front walls to a 4 px curb (hides the agent's feet, needs the figure drawn between two layers, a second choice the developer did not ask for; offered as a question in T080); drawing the back walls in the same color as the outside (reads as a wall seen from outside; the shade said inside, which R15 found not enough); a second drawing path for houses and offices (FR-016).
