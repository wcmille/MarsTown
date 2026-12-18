# Feature Specification: Building Visuals

**Feature Directory**: `specs/012-building-visuals`

**Created**: 2026-12-16

**Status**: In progress (2026-12-16); US7 (the feature number on the roof) built 2026-12-18; owed: the developer's approval of the candidate images and of US7 (T094)

**Input**: Vision feature 12, "Building visuals" (`docs/MarsTown_Vision.md`). Approved concept mockup (sample data): https://claude.ai/artifact/DkUBT8DPP9PqUoTWC9ccbs and the boards in [docs/mockups/](../../docs/mockups/README.md) (boards in `2026-12-16/`) (`stages.png` is this feature's board; `agents.png` shows the roof cut away).

**Scope (re-scoped 2026-12-16)**: this feature was written before feature 004 was built. 004 (`src/MarsTown.Scene`) and 005 already draw the labeled building, its floors (solid, tentative and outline), the faint floor lines, the 30-floor cap, the progress bar, the stale mark, the agent inside and a cutaway placeholder, and they render scenes to golden images. This feature now covers only what is missing, as an extension of `MarsTown.Scene` (and `MarsTown.Game` for sprites). It adds no second drawing path and no new library. The audit with evidence is in [research.md](research.md) R0 and the summary is in History below.

## User Scenarios & Testing *(mandatory)*

Scenarios that 004 already builds and tests are listed once under "Already built" in each story and are not repeated as work; they stay true and stay covered by 004's tests and golden images.

### User Story 1 - Read a feature's stage from its building (Priority: P1)

The developer looks at a feature's building and knows its stage without reading text. A spec only is a flat blueprint overlay. A feature with a plan is a low 3D hologram. With tasks it is an annotated hologram: one outline floor per task with a faint line at each floor boundary, as tall as its task count, and its label shows the count. Once work is in progress it becomes solid and takes form. A finished building also shows lit windows and a flag on its roof. Each stage looks clearly different, in shape or texture and not only color.

**Why this priority**: Showing progress at a glance is the heart of the game.

**Independent Test**: A fixture colony with six features, one per picture of `stages.png` (Draft blueprint, Planned blueprint, plan only, tasks none done, in progress, done); scene tests on the primitives and a golden candidate image.

**Already built (004, evidence in research R0)**: solid floors for done tasks and an outline for the rest (US1 sc.4 and part of sc.3, `Us2ProgressTests`); the annotated hologram's outline floors when nothing is done (`progress.json`, 0 of 10); a low placeholder box before tasks exist (`Us1ColonyTests` sc.1).

**Acceptance Scenarios (remaining)**:

1. **Given** a feature whose stage is `blueprint` (spec only, no tasks), **When** drawn, **Then** it shows as a flat overlay on the ground with a dashed edge and no walls, no roof and no floors.
2. **Given** a feature whose stage is `hologram` (a plan, no tasks yet), **When** drawn, **Then** it shows as a low box of one outline floor with a plain (not dashed) edge. A feature with no tasks and a missing or unrecognized stage is drawn the same way as the hologram.
3. **Given** a feature with tasks and none done, **When** drawn, **Then** it is one outline floor per task (4 px each, up to 30) with a faint floor line at each boundary between floors (`floor_outline`, `floor_line`) under an outline `roof`, and its label shows the task count; a feature with a plan only is the low `floor_hologram` box of one floor with no floor lines and no task count, so the two differ in height and texture, not by color. No task tags are drawn (removed 2026-12-16; the earlier text asked for tags T1 and T2 on the lowest two floors, as the mockup shows). With exactly one task the annotated hologram and the plan-only box have the same body (one outline floor, no floor lines); only the label's task count tells them apart (see Edge Cases).
4. **Given** a feature with all tasks done (at least one task), **When** drawn, **Then** it is fully solid with no outline above it, with lit windows on its walls, and a flag shows on its roof.
5. **Given** a feature with some tasks done but not all, **When** drawn, **Then** no flag and no lit windows show. A feature whose remaining tasks are all only tentative (004 T043) is not finished and shows no flag.
6. **Given** a feature whose last task becomes done, **When** drawn, **Then** the flag and windows appear in the next draw, and the scenes before and after differ.
7. **Given** the six stages, **When** every color is set equal, **Then** the six pictures still differ from one another (not by color alone, FR-016 of 004).

---

### User Story 2 - Height shows the number of tasks (Priority: P1)

A building's height is its number of tasks, up to a cap of 30 floors. The solid part is the completed tasks and the outline above it is the remaining tasks. A faint line marks each task's floor. A progress bar also shows completion. Before tasks exist the building has a low placeholder height. 004 built all of this except one rounding rule.

**Why this priority**: Height is the main measure the developer reads.

**Independent Test**: Scene tests with fixtures of 1 of 40, 1 of 400, 39 of 40 and exactly 30 tasks.

**Already built (004)**: no tasks gives the placeholder height and an empty bar; 10 tasks with 4 done give 4 solid floors, 6 outline floors and 40%; a faint line on both walls at every floor boundary; all done gives a full bar and no outline; 40 tasks with 10 done give 30 floors, the label with the true count and 25%; above 30 tasks the solid part is 30 x done / total rounded down; the bar draws the model's number; one task is singular in the label; a changed task list changes the height because the scene is a pure function (US2 sc.1 to sc.6).

**Acceptance Scenarios (remaining)**:

1. **Given** a feature with more than 30 tasks and at least one done, **When** drawn, **Then** at least one floor is solid, and at most 29 are solid until every task is done (1 of 40 gives 1 solid floor; 39 of 40 gives 29).
2. **Given** a feature with exactly 30 tasks, **When** drawn, **Then** it is 30 floors high with one floor per task (a boundary test; the code already does this).

---

### User Story 3 - See which specs are cleared for construction (Priority: P1)

A Draft spec and a Planned spec look different. Planned means the developer approved it as ready to build; it is shown by survey stakes ("cleared for construction"): a stake with a small flag at each corner of the footprint (the lot, since 2026-12-16, US6), and a grid on a flat blueprint. Only the developer marks a spec Planned; the picture always follows the spec's status line as the colony model supplies it (the file is the final authority, see feature 3) and never decides it. The stakes disappear when the last task is done.

**Why this priority**: The developer needs to see which specs they approved and which await their decision.

**Independent Test**: Fixture colony with a Draft and a Planned spec at each stage; expect stakes only on the Planned ones; a status line set by a non-developer is still drawn as written.

**Already built**: nothing. 004 reads `status` and `status_synced` but draws neither stakes nor anything from the status (the status only feeds the stale mark through `status_synced`).

**Acceptance Scenarios**:

1. **Given** a spec whose status is Draft, **When** drawn, **Then** it has no survey stakes, at any stage (a Draft spec that has a plan is a hologram without stakes, per `docs/mockups/README.md`).
2. **Given** a spec whose status is Planned and which has no plan, **When** drawn, **Then** the flat blueprint shows a grid and a stake with a flag at each of its four corners.
3. **Given** a Planned spec that moves on to plan, tasks and building, **When** drawn, **Then** the stakes remain at the corners of the building until the last task is done.
4. **Given** a Planned spec whose last task becomes done, **When** drawn, **Then** the stakes are gone and the roof flag shows (the two never show together).
5. **Given** a non-developer sets the status line to Planned in the file, **When** the colony is derived, **Then** the picture shows the stakes, following the status line; the colony model flags the change as not made by the developer (features 3 and 6), and the scene does not decide it.
6. **Given** a status of In progress (see the question below), **When** drawn, **Then** the stakes show until the last task is done; a status of Built or Done never shows stakes.

---

### User Story 4 - See the agent inside the building (Priority: P2)

When an agent is inside a building, the building is cut away so the agent is visible. When the agent leaves, the roof closes. 004 drew a placeholder on every building with an agent inside (only a dashed roof outline over the two front walls), and 005 reuses it for working agents and sleepers. **Amended 2026-12-16** (developer: "I think there is a bug where the cutaway cuts away the back walls, not the front walls."): the placeholder is a bug, not a look to keep. It removes the roof but keeps the two front walls (the faces nearest the viewer), which hide the agent, and it never draws the back walls at all. The real cutaway of an isometric building takes away the FRONT walls and shows the BACK walls from inside, with the floor, so the agent stands in view. This story fixes the rule (sc.1, sc.2, built) and now specifies that real drawing (sc.3 to sc.7) for every building type that has a roof.

**Why this priority**: Agents at work are the other half of the picture.

**Independent Test**: Scene tests with an agent at a building of each stage, with and without (primitive parts: back walls and floor present, no front wall or roof part); the same for a house with a sleeper and an office; golden candidates for the real cutaway (the developer's report is the decision to build; no mockup approval is awaited, see the DECIDED line of 2026-12-16 below).

**Already built (004, 005)**: Hodor at a building with tasks gives a cutaway line and the agent figure inside it, and the other buildings keep their roofs (`Us3CutawayTests` sc.1, sc.2); the agent is drawn after the building; an expired or elsewhere agent is not inside (`Us3CutawayTests`, 005's `PresenceSceneTests`); golden `cutaway.png`.

**Acceptance Scenarios (remaining)**:

1. **Given** an agent inside a building at the blueprint or hologram stage, **When** drawn, **Then** the agent is visible with no cutaway (there is no roof to cut).
2. **Given** an agent inside a building at the annotated hologram or solid stage, **When** drawn, **Then** the roof is cut away and the agent is visible (built as the dashed line; the line stays, see sc.3); with progress 0 this is a cutaway over an outline.
3. **Given** a building that has a roof (annotated hologram or solid, finished or not) with an agent inside (amended 2026-12-16, replaces "waits for a mockup"), **When** drawn, **Then** the FRONT walls are not drawn at all: of the body's four ground edges, the two nearest the viewer (the left-front edge from the left corner to the bottom corner, and the right-front edge from the bottom corner to the right corner, the +tx and +ty side that `Walls` draws today) have no wall, no floor-kind polygon and no floor line; the two BACK walls (the left-back edge from the left corner to the top corner and the right-back edge from the top corner to the right corner) are drawn from the ground to the building's height as inner faces, drawn in the interior palette of FR-023 (a pale warm panel with a baseboard and a trim line, clearly not the outer wall colors; SUPERSEDED 2026-12-16 by the developer's remark "Interior walls should look different than exterior walls.": the earlier text here said "shaded darker than the outer walls", a 70 percent shade of them), with the same floor kinds as the outside would show (solid floors filled, tentative dashed, outline floors outline only), the faint floor lines on them and 4 px per floor as before; the interior floor (the body diamond at ground level) is drawn as flat ground inside; the roof is not drawn; and the dashed amber open-roof line (`cutaway`, the whole body diamond at the building's height, as today) is drawn on top of the back walls as the cut edge. The agent figure stands at the lot's center on the floor in view, with no wall in front of it. The height of the building, its label, its bar and the lot are unchanged.
4. **Given** a finished building (lit windows, roof flag) with an agent inside, **When** drawn, **Then** the lit windows are drawn on the back walls (the front walls that carried them are gone) and the roof flag stands on the top corner of the back walls (the roof it stood on is open); a building with tasks remaining draws neither, as before.
5. **Given** a house with a sleeper inside (005 FR-018), an occupied office (box or hexagon, 014) or the colony center with someone inside, **When** drawn, **Then** the same rule applies: a house shows its two back walls, the floor at ground level (not at the eaves as the placeholder drew it), no door (the door is on a front wall) and the dashed line at the eaves; an office shows its back walls (two for the box, the three far faces for the hexagon), its floor and the dashed line, with its lit windows on the back walls; the colony center already conforms (it draws the plaza floor, two `back_wall` polygons and the dashed line when someone is inside, and never any front wall) and is unchanged. An empty house, office or building keeps its roof and its front walls exactly as drawn today.
6. **Given** a building with the cutaway, **When** its lot, hover and click area, label, progress bar, stale mark, stakes and survey or finding tags are read, **Then** they are unaffected: the lot is the same first polygon, the label, bar, mark and tags stay at the same points (they are placed from the building's height, which is unchanged), the stakes stand on the lot corners; hover and click still name the building on the lot (margin included), the floor and the back walls (the hit polygons of the same object); the only area that stops naming the building is the open air where the front walls were, which is not a place the building occupies any more. The agent figure and its shadow are still separate objects drawn after the building (painter's order is unchanged), so nothing of the building covers the figure; because no front wall is drawn there is no need to draw the building in two layers around the figure.
7. **Given** a blueprint or hologram stage with an agent inside, **When** drawn, **Then** there is no cutaway of any kind (no back walls, no floor, no dashed line); the agent is drawn on or in the flat outline as before (sc.1).

---

### User Story 5 - Replace placeholders with real art without changing the model (Priority: P3)

The MVP draws shapes by code with no asset files. This feature adds the pipeline that lets proper sprites replace those shapes, without changing how the colony is derived. The developer can compare the real game with the approved mockup through golden images.

**Why this priority**: It makes later polish possible; the earlier stories work with shapes.

**Independent Test**: Render a scene with shapes and with a sprite set; the colony view is identical and both match their images.

**Already built**: nothing for sprites. The image renderer and golden-image comparison exist (004 `PrimitiveRenderer`, `--render`, `GoldenTests`).

**Acceptance Scenarios**:

1. **Given** a sprite for a part of a building, **When** drawn, **Then** the sprite replaces that part's shapes.
2. **Given** a missing sprite or no sprite set, **When** drawn, **Then** the shapes are used, and the scene equals the scene drawn without a sprite set.
3. **Given** the same colony, **When** drawn with and without sprites, **Then** the derived colony view is identical.

---

### User Story 6 - A building stands on its lot, not edge to edge (Priority: P2, added 2026-12-16)

The developer: "The feature buildings are 2x2 and go all the way to the edge. I don't want them to go all the way to the edge." Today a building's walls and roof fill the whole 2 by 2 tile area (`Layout.BuildingSize = 2`; buildings at (3, 6) in rows of four at pitch 3, Watney coordinates; at (3, 8) since 2026-12-16, 004 T081), so neighbors in a row look like one wall with a 1-tile alley. After this story each feature has a **lot**, the 2 by 2 tile area, drawn as a flat patch of ground, and the **body** (the walls, floors, roof, blueprint and hologram) stands inset on it with a margin of bare ground all round. Nothing else moves: the tile, the layout, the pitch, the heights and the floors are as before.

**Why this priority**: it is the developer's request and it changes how every building reads; the stage, height and progress rules (US1 to US5) are untouched.

**Independent Test**: scene tests on the primitives' coordinates (the body's ground corners are the lot's corners moved in by the margin; the lot is the full 2 by 2); a hover test on the margin; unchanged-height tests; golden candidates.

**Already built**: nothing. 004 draws the body on the whole footprint and no lot.

**Acceptance Scenarios**:

1. **Given** any feature building, **When** drawn, **Then** a `lot` polygon covers exactly its 2 by 2 tile area at ground level, drawn first (under the body), and the body's ground diamond (the foot of the floors, or the blueprint, or the hologram box) is the lot's diamond moved in by 1/4 tile on every side, so it is 1.5 by 1.5 tiles (16 px along x and 8 px along y in from each lot corner, and 8 px down at the top corner). No wall, floor, roof, flag or window primitive reaches a lot edge.
2. **Given** two buildings side by side in a row (1 tile apart) and two rows (1 tile apart), **When** drawn, **Then** the bare ground between their bodies is 1.5 tiles wide along each axis (1/4 + 1 + 1/4), and the two bodies never touch.
3. **Given** any stage (blueprint, hologram, annotated hologram, solid, finished), **When** drawn, **Then** the body is inset the same way and its height is unchanged: 4 px per floor, the 30-floor cap, the placeholder and hologram heights, so the same colony gives the same floor count and the same top-corner height above the ground as before.
4. **Given** a Planned spec, **When** drawn, **Then** the survey stakes stand at the four corners of the lot (the surveyed plot) and the blueprint grid covers the inset blueprint; with the last task done the stakes are gone and the flag shows, as in US3.
5. **Given** a building with an agent inside, **When** drawn, **Then** the agent stands at the middle of the lot (the same point as before, the lot's center is the body's center) and the cutaway outline follows the body's roof. (Superseded for two or more agents 2026-12-18, 005 FR-025.)
6. **Given** the mouse over the lot but outside the body (the margin), **When** hover is read, **Then** it names the building, and so does the mouse over the body; a click there selects the same object. The hit area is the whole 2 by 2 lot plus the body's raised walls (D3).
7. **Given** the building's label, progress bar, STALE mark, finding or beacon tags (014, 006) that sit above the building, **When** drawn, **Then** they stay where they are: centered over the lot's center and above the roof as before (the body's top and the margin change by at most the 8 px the top corner moves down, and no tag overlaps the roof).
8. **Given** the same colony, **When** drawn with and without a sprite set, **Then** a sprite's bounds follow the body (not the lot), the lot is always a shape, and the derived colony view is identical.
9. **Given** the house row, the colony center, the offices, Watney's data core, the farm and the alien sites, **When** drawn, **Then** they are unchanged by this story (only feature buildings are inset; D5).

---

### User Story 7 - The feature number on the roof (Priority: P2, added 2026-12-18)

Each feature building carries its spec's feature number stenciled on its roof (approved style B: a dark number on a light painted panel), so the developer finds a feature without hovering.

**Independent Test**: scene tests per stage and per view; golden candidates.

**Acceptance Scenarios**:

1. **Given** a building with a roof (annotated hologram, solid or finished) and no one inside, **When** drawn with no hover, **Then** a light panel with the dark feature number lies on the roof.
2. **Given** the view is turned (004 US13), **When** drawn, **Then** the panel and number turn with the roof.
3. **Given** the roof is cut away, **When** drawn, **Then** there is no panel or number.
4. **Given** a building with no roof yet (blueprint, hologram), **When** drawn, **Then** there is no panel or number.

---

### Edge Cases

- A very large number of tasks: height stops at 30 floors, the label shows the true count, and the floor lines stay readable (built in 004).
- A feature with spec status Planned but no plan: stakes on the blueprint, with the grid.
- A feature with all tasks done and status Planned: no stakes, a roof flag.
- A tasks file with zero tasks: placeholder height, as before tasks, drawn as the model's stage says.
- A feature that is deleted: its building disappears (the scene is rebuilt from the model, built in 004).
- A building with an agent and a progress of 0: the roof is cut away over outline floors (annotated hologram); the two back walls are outline walls and the interior floor is drawn.
- A building of 30 floors (120 px) with an agent inside: the back walls are 120 px tall and the dashed line is at the top; the agent figure (about 24 px) stands in front of the back walls, so it is seen against them, and the dashed line's front edges pass behind it in painter's order only where the figure overlaps them; the line is the only thing in front of the floor.
- Two agents inside one building (or a working agent and a sleeper in a house): one cutaway, the same drawing; the figures follow 005's spots.
- An agent who walks out: the next draw closes the roof and puts the front walls back; nothing is stored between builds.
- A tentative-floor or 40-task building with an agent inside: the back walls keep the floor kinds and dashes (dashed tentative back walls, the scaled solid part above 30), and the floor lines on them.
- A feature with tasks all merged done is finished only when the merged done count equals the total; tentative floors never count.
- A building at the end of a row or the first row (tile (3, 6), now (3, 8) after 004 T081): the lot is still the full 2 by 2 and the margin stays inside it, so nothing is drawn nearer the data core, the offices, the farm or an alien site than before (clearances only grow).
- A building with 30 floors and a flag: the body is 1.5 by 1.5 tiles at the foot and 120 px tall; the flag and windows are placed on the body's walls, not on the old walls.
- A blueprint (flat) sits inset on its lot, so the lot and the dashed blueprint edge are both visible and distinguishable (the lot has a plain thin edge, the blueprint a dashed one).
- A stale building's shade and a hovered building's highlight cover the body, and the lot keeps its own color, so STALE and hover do not hide the margin.
- A feature with exactly one task and none done (amended 2026-12-16, tags removed): its body is one outline floor with no floor lines, the same shape as the plan-only hologram box (the part names differ, `floor_outline` and `roof` against `floor_hologram`); the label's task count ("1 task") is the only difference a viewer sees. Two or more tasks differ in height and floor lines. The developer may later ask for a visible mark for this case; none is drawn now.
- A feature whose stage disagrees with its counts (for example stage `solid` with no done tasks): the floors follow the counts as in 004; the stage only picks blueprint or hologram for a feature with no tasks.

## Requirements *(mandatory)*

### Functional Requirements

Each line says whether it is built. "Built" requirements stay as regression coverage only.

- **FR-001**: The system MUST draw each feature at the stage shown by its files: blueprint (spec only), hologram (plan), annotated hologram (tasks), solid (in progress), with the stages distinguishable without color. *Partly built: solid and outline floors exist; the blueprint, the hologram and the finished look do not.*
- **FR-002**: A building's height MUST equal its number of tasks (in floors), up to a cap of 30; the solid part MUST equal the completed tasks and the outline above it the remaining tasks; above 30 tasks the height stays at 30 and the label shows the true count; the solid part above 30 tasks is 30 x done / total rounded down, at least 1 once a task is done and at most 29 until all are done. *Built, except the minimum of 1 solid floor (US2 sc.1).*
- **FR-003**: Before tasks exist, a building MUST have a low placeholder height, except a blueprint, which is flat. *Built as a low box for every no-task feature; the flat blueprint is not built (US1 sc.1, sc.2).*
- **FR-004**: A faint line MUST mark each task's floor. *Built: a faint line on both walls at every boundary between two floors (`Us2ProgressTests` sc.1); the top edge is the roof.*
- **FR-005**: A progress bar MUST show completion as the number the colony model supplies; the scene MUST NOT compute progress itself. *Built (`The_bar_draws_the_progress_from_the_model_even_when_it_disagrees_with_the_counts`).*
- **FR-006**: A Planned spec MUST show survey stakes until its last task is done; a Draft spec MUST NOT. *Not built.*
- **FR-007**: The picture MUST always follow the spec's status line as the colony model supplies it; the scene never decides or rejects a status. *Not built (the status is read and never drawn).*
- **FR-008**: When an agent is inside a building that has a roof (annotated hologram or solid), its roof MUST cut away to show the agent; otherwise the roof MUST be closed; a blueprint or hologram has no cutaway. **Amended 2026-12-16**: "cut away" means the FRONT walls (the two nearest the viewer) are not drawn and the BACK walls, seen from inside, and the interior floor are drawn, with the dashed amber open-roof line on top of the back walls as the cut edge (US4 sc.3); the back walls use the interior palette of FR-023 (amended 2026-12-16: the earlier "70 percent shade of the outer walls" is SUPERSEDED). *Built (stage rule T015 to T017; back walls, interior floor and no front wall T063 to T089).*
- **FR-009**: Buildings MUST be labeled with the feature number and name. *Built (004: `001 Alpha`, shortened when long, with the task count after a dot).*
- **FR-010**: A sprite pipeline MUST let sprites replace shapes, with a shape fallback, and MUST NOT change the derived colony. *Not built.*
- **FR-011**: Scenes MUST render to an image in tests so the game can be compared with approved golden images and the mockup. *Built (004 `--render`, `GoldenTests`).*
- **FR-012**: A building MUST be redrawn when its spec, plan, tasks or status changes. *Built for the redraw (004 rebuilds the scene from the model every 2 seconds and on focus, `MapSessionTests`); a status change needs the stakes (FR-006).*
- **FR-013**: Heights of buildings with more than 30 tasks MUST be capped at 30 floors, with the true count in the label. *Built (`Us2ProgressTests` sc.4).*
- **FR-014**: A building with all tasks done MUST show lit windows and a flag on its roof, so a finished building looks different from one in progress; a building with tasks remaining MUST NOT show them. *Not built.*
- **FR-015**: (amended 2026-12-16) A building at the annotated hologram stage (tasks, none done) MUST differ from the plain hologram by its drawing and its label: one outline floor per task (4 px each, up to 30) with a faint floor line at each boundary between floors (`floor_outline`, `floor_line`) under an outline `roof`, and its label shows the task count; a feature with a plan only is the low `floor_hologram` box of one floor with no floor lines and no task count. No task tags: no part `task_tag` or `task_tag_box`, and no text `T1` or `T2`, is drawn on any building at any stage. *Built (the tags removed, T054 to T058; superseded wording: "MUST show task tags on its wall").*
- **FR-016**: This feature MUST add no second drawing path: every new element is drawn by `MarsTown.Scene` through the same primitives, with a part name, so the sample sheet, the hover and the golden images see it. *New.*

- **FR-017** (added 2026-12-16): A feature building MUST be drawn as a body inset on a lot: a `lot` polygon covers its whole 2 by 2 tile area at ground level (drawn under everything else of the building), and every body primitive (floors, floor lines, roof, cutaway, blueprint, hologram box, windows, flag, sprites) sits on the 1.5 by 1.5 tile diamond that is the lot moved in by `Layout.BuildingInset` = 1/4 tile on each side. The tile, the layout, the pitch, `BuildingSize` as the map object's footprint and every height and floor rule are unchanged. *Built (T037-T047).*
- **FR-018** (added 2026-12-16): Survey stakes MUST stand at the corners of the lot; the blueprint grid MUST cover the inset blueprint. *Built (T039, T044).*
- **FR-019** (added 2026-12-16): The hover and click area of a feature building MUST be the whole lot plus the body (the margin is part of the building), the agent's spot MUST stay the lot's center, and labels, bars, marks and tags MUST stay where they are. *Built (T038, T040, T045).* (Amended 2026-12-18: the spot clause is superseded by 005 FR-025 to FR-027: one agent stands at the lot's center, several stand at their own points inside the building.)
- **FR-021** (added 2026-12-16, the cutaway bug): The cutaway MUST show what is inside, not what is in front. For every building that has a roof and an agent inside (a feature building with tasks, solid or annotated hologram, finished or not), the two front walls (the faces on the +tx and +ty side, nearest the viewer) MUST NOT be drawn and the two back walls (far side) and the interior floor MUST be drawn, as in US4 sc.3. The building's height, its lot, label, bar, stale mark, stakes, hover area (lot, floor and back walls) and the agent figure's draw order are unchanged. *Built (T064-T075).*
**FR-023** (added 2026-12-16, the interior look): the inner faces of a cutaway MUST look different from the outer walls of the same building, independent of its stage color. Every back-wall face (`back_wall`) of every cutaway (feature building, house, box and hexagon office, colony center) is drawn in the interior palette, a pale warm panel family that no exterior or stage wall color uses: `Palette.InteriorPanelLeft` #D8C4A0 for the left-back face (and the hexagon office's middle face) and `Palette.InteriorPanelRight` #C4B08C for the right-back face, with edge `Palette.InteriorEdge` #6B5A40; a baseboard strip `Palette.InteriorBaseboard` #5A4632, 4 px tall, runs along the floor on each back face (part `back_baseboard`) and a trim strip `Palette.InteriorTrim` #F3EAD6, 2 px tall, runs along the top edge (part `back_trim`); the faint floor lines on the back faces use `InteriorEdge` at alpha 0x66 and the lit windows keep their yellow with an `InteriorEdge` outline. The floor kinds keep the stage rules: solid floors filled (panel colors), tentative floors dashed (panel colors, dashed edge), outline floors outline-only (no fill, edge `InteriorTrim`, so the 0 of 8 annotated hologram still reads as outline floors), with the baseboard and trim strips on every kind. The exterior walls keep their stage colors and floor kinds exactly as drawn today for a building with nobody inside. `Palette.Interior(Rgba)` (70 percent of an outer wall color) is removed. The colony center's two back walls (18 px, today shades of `Palette.Plaza`) change to the same panel colors, baseboard and trim; its plaza floor and dashed line do not change. No seams or panel lines are drawn (rejected as clutter at 1 px). *Built (T082-T086).*
- **FR-022** (added 2026-12-16): The same rule MUST apply to the other roofed buildings that open when someone is inside: a house with a sleeper (005 FR-018), an occupied office (014; the hexagon office shows its three far faces) and the colony center (004 FR-024, already conforming: plaza floor, two back walls, dashed line). 004 FR-007, 005 FR-003 and FR-018 describe the placeholder and are read as amended by this requirement (cross reference only; those specs are not edited). *Built (T065, T071-T073).*
- **FR-020** (added 2026-12-16): Only feature buildings are inset; houses, the colony center, the offices, the data core, the farm and the alien sites are unchanged by this requirement. *Built (nothing to build; T046 and the scene pins show only the building kind changed).*
- **FR-024** (added 2026-12-18): Every feature building that has a roof MUST show its spec's feature number stenciled on it: a dark number on a light painted panel (style B, approved by the developer), shown at rest (an exception to 004 FR-020), told apart by light and dark, not color. The number is that of the spec's directory.
- **FR-025** (added 2026-12-18): The panel and number MUST be fixed to the roof plane and turn with it at all 8 views (004 FR-031). There MUST be none when the roof is cut away or the building has no roof.

### Key Entities

- **Lot**: the building's 2 by 2 tile area drawn as flat ground (part `lot`); the body stands on it inset by 1/4 tile.
- **Cutaway**: the open state of a building that has a roof and an agent inside (amended 2026-12-16): back walls, interior floor and the dashed line, no front wall, no roof.
- **Building**: the picture of one feature, built by `SceneBuilder` from a `FeatureView`: stage, floors (solid, tentative, outline), stakes (yes/no), roof flag and windows (yes/no), roof state (closed or cutaway), label. No new class holds these; they are decided in `SceneBuilder` from the view.
- **Stage**: blueprint, hologram, annotated hologram or solid, as the model's `stage` field.
- **Sprite set**: optional images that replace shapes, with a shape fallback (US5).

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: The developer names the stage of each building correctly from the picture alone in a review of the stages golden image.
- **SC-002**: For every fixture of up to 30 tasks, the count of drawn floors equals the number of tasks, and the solid floors equal the done count; above 30 tasks, 30 floors are drawn, the label shows the true count, and the solid floors are at least 1 once a task is done. *Built except the minimum.*
- **SC-003**: Completing one task changes the picture by exactly one floor in the next draw. *Built for up to 30 tasks.*
- **SC-004**: Planned and Draft specs are distinguishable in 100% of fixtures. *Not built.*
- **SC-005**: On a building that has a roof (annotated hologram or solid), a cutaway appears if and only if an agent is inside; on a blueprint or hologram there is no cutaway. A cutaway draws the back walls and the floor and no front wall or roof part (amended 2026-12-16). *Built.*
- **SC-006**: Golden images match for the six stages, stakes, floor lines, roof flag, windows, roof cutaway, the 30-floor cap and a sprite fallback. *Floor lines and the cap are in 004's approved goldens; the placeholder cutaway in `cutaway`, `presence` and the others is replaced by the real cutaway as candidates (amended 2026-12-16, plan "Cutaway: back walls"); the rest are new candidates that wait for the developer's approval.*
- **SC-007**: Swapping shapes for sprites changes no colony view and, with no sprite set, no primitive. *Not built.*
- **SC-012** (added 2026-12-16): In a scene with an agent inside a building that has a roof, the building's primitives hold back-wall polygons and an interior floor and no front-wall or roof polygon, for a feature building, a house with a sleeper and an office; the building's height, lot, label, bar and figure position are the same as in the same scene with nobody inside. *Built (T064-T066).*
- **SC-008**: No image in `tests/MarsTown.Game.Tests/Golden/` is edited by this feature. A golden whose picture changes keeps its approved file and gets a candidate in `Golden/candidates/` until the developer approves it. *New.*

- **SC-013** (added 2026-12-16, the interior look): In a scene with an agent inside a roofed body, every `back_wall` polygon's fill (or, for an outline floor, its edge) is a `Palette.Interior*` color and differs from every exterior wall color the same building draws at any stage; every back face has one `back_baseboard` (4 px) and one `back_trim` (2 px) part; with nobody inside no `Palette.Interior*` color appears in the scene. *Built (T082).*
- **SC-009** (added 2026-12-16): For every fixture (all six stages, 1 to 30 floors, a blueprint, a finished building), the body's lowest points are the lot's corners moved in by exactly 1/4 tile, no body primitive has a point outside that diamond at ground level, and every `lot` polygon is the full 2 by 2 diamond. Floors, heights and primitive counts of the body are the same as before the change. *Built (T037, T038).*
- **SC-010** (added 2026-12-16): The mouse in the margin of a lot names the building; the agent's spot, the label anchor and every other map object's primitives are unchanged (tests compare them with the values before the change). *Built (T038, T040).* (Amended 2026-12-18: "the agent's spot" is that of a lone agent, 005 FR-027.)
- **SC-014** (added 2026-12-18): At all 8 views, a roofed, unoccupied feature building has the panel and number inside its roof polygon, and a cutaway, blueprint or hologram building has none (tests).
- **SC-011** (added 2026-12-16): No image in `Golden/` is edited for this change; every image that shows a feature building is a candidate (see "Images that change" in plan.md) and the developer's "no approval wait" rule applies. *New.*

## Dependencies

- Feature 3, Colony model: stages, task counts, progress number, status, actors and permissions (`features[].stage`, `status`, `status_synced`, `tasks_done`, `tasks_remaining`, `placeholder_height`, `progress`).
- Feature 4, Map, UI shell and Watney's data core (Done): the scene library `MarsTown.Scene` that this feature extends, the renderer, the golden-image mechanism, the sample sheet, and the tentative floors of T043 (a finished building is decided on merged done tasks only, so tentative floors never give a flag).
- Feature 5, Agent presence (Done): where agents are inside buildings; its presence drawing reuses the cutaway this feature changes, so its tests and goldens (`presence.png`) must be re-run.
- Feature 6, Colony center desk: Mark Planned (the developer's way to make a spec Planned; the file's status line is the final authority).
- Feature 8, Farm and sols: shares the golden-image pipeline and its candidate mechanism (not required to build).

## Assumptions

- The approved mockup is a concept with sample data; the style guide (`docs/style-guide/buildings.md`, `map.md`) is the definitive description of how it looks, and it wins over the mockup. The style guide's building rules (stakes, flag, lit windows, 4 px per floor, the 30-floor rule) match this spec.
- "In progress" means at least one task is done (the tasks file has no in-progress marker); "solid fully" means all tasks done. Only done and not done are drawn.
- The stage of a feature comes from the model's `stage` field; the scene does not derive it. For a feature with tasks the floors come from the counts, as in 004.
- The faint line per task, the stakes, the flag, the windows and the outline are drawn by code in the MVP; no asset files (004 FR-013). The sprite pipeline is the only part that reads image files, and only from a folder the developer names.
- The progress bar stays above the building as built in 004; it is drawn from the model number.
- Survey stakes also appear on a Planned feature that has moved to later stages, until its last task is done.
- Drawing changes alter most existing golden images (every fixture with a Planned or finished feature). Existing approved images stay as they are; new renders wait as candidates (SC-008).

### Open Questions

- DECIDED: draw only done and not done; solid when at least one task is done. No underway state is built or drawn (the data source does not exist, and `stages.png` says "Only done and not done are drawn"). Add one only if feature 3 adds a marker or an agent report names the task.
- DECIDED: a fixed floor height up to 30 tasks; above that the height stops at 30 floors and the label shows the true count.
- DECIDED: the stakes disappear when the last task is done.
- DECIDED: a finished building shows a flag on the roof (and lit windows), so done looks different from in progress.
- DECIDED: the blueprint is flat (the mockup and the style guide win over 004 FR-002's "low placeholder height" for a spec-only feature); 004's one assertion for it is updated (plan, Complexity Tracking).
- DECIDED: the faint floor lines follow what 004 built and the developer approved: a line at each boundary between floors on both walls, so n floors have n - 1 lines per wall.
- DECIDED (2026-12-16, developer's standing rule): how to treat the approved golden images that the new drawing changes (most of them, because their fixtures have Planned or finished features). Decision: do not edit any file in `Golden/`; for each affected golden test, render the new scene to `Golden/candidates/<name>.png`, mark that test as awaiting approval (as 004 did for `tentative` and 008 for `farm`), and let the developer approve each image individually by moving it up. The alternative, rewriting the fixtures so nothing changes, is not possible for the finished and blueprint fixtures.
- DECIDED (2026-12-16, developer's standing rule): does a status of In progress count as cleared for construction? 003 reads Draft, Planned, In progress, Built and Done, and the project's own specs move from Planned to In progress while they are built, which would drop the stakes too early. Decision: stakes while the status is Planned or In progress and the last task is not done; never for Draft, Built or Done.
- SUPERSEDED (2026-12-16 by the developer's bug report, the DECIDED line below the next): DECIDED (2026-12-16, developer's standing rule): the real roof cutaway for a solid building has no mockup (`agents.png` shows only an unfinished building with an open top). Decision: this feature fixes the rule now (US4 sc.1, sc.2) and keeps 004's dashed placeholder as the cutaway; the real drawing (US4 sc.3, T018-T021) waits for a new mockup that the developer approves.
- DECIDED (2026-12-16, developer: "I think there is a bug where the cutaway cuts away the back walls, not the front walls."): the placeholder cutaway is a bug and is replaced by the real one now, with no mockup approval awaited (the developer's report is the decision to build it; a mockup board is made first as an optimistic guide, per Orchestration_Notes_Picard item 9, and the work continues). Rule: an occupied building with a roof draws the back walls and the floor and no front wall, with the dashed amber line as the cut edge on top of the back walls (US4 sc.3 to sc.7, FR-021, FR-022, research R14). The old line above is kept as history. Choices taken (changeable, one constant or one function each): the front walls are cut away completely, not lowered to a curb (a curb would hide the agent's feet and force a two-layer draw around the figure); the interior floor is a flat ground-tone diamond (`cutaway_floor`); the back walls are shaded 70 percent of the outer wall colors so the inside reads darker (SUPERSEDED 2026-12-16 by the DECIDED line below: the interior look is a distinct pale panel family, FR-023); the dashed line is the whole roof diamond as today, so the part `cutaway` and its tests stay; the lit windows move to the back walls and the roof flag to the back top corner; the hit area of the building no longer includes the open air where the front walls stood. **Not asked, to confirm with the developer (does not block):** whether he would rather see a low curb (4 px) on the front edges, and whether the open air where the front walls were should still count as the building for hover.
- DECIDED (2026-12-16, developer: "Interior walls should look different than exterior walls."): the interior face of a cutaway is its own look, not a shade of the outside (FR-023, SC-013, research R15). The line above that says the back walls are shaded 70 percent of the outer wall colors is SUPERSEDED (kept as history). One design: pale warm panels, `InteriorPanelLeft` #D8C4A0 and `InteriorPanelRight` #C4B08C, edge `InteriorEdge` #6B5A40; baseboard `InteriorBaseboard` #5A4632 4 px; trim `InteriorTrim` #F3EAD6 2 px; no seams. Changeable by palette constants and the two strip heights. The colony center conforms (its back walls take the same colors).
- SUPERSEDED (2026-12-16 by the developer's amendment, next line): DECIDED (2026-12-16, developer's standing rule): task tags are T1 and T2 only, on the lowest two floors, as the mockup shows (research R11).
- DECIDED (2026-12-16, developer: "Make an amendment to remove that micro-feature"): the task tags T1 and T2 are removed (FR-015, US1 sc.3, research R13, tasks T054 to T062). A feature with tasks and none done is told from a plan-only feature by its drawing: one outline floor per task (4 px each, up to 30) with a faint floor line at each boundary between floors (`floor_outline`, `floor_line`) under an outline `roof`, and its label shows the task count; a feature with a plan only is the low `floor_hologram` box of one floor with no floor lines and no task count.

### Decisions for the lot and inset (added 2026-12-16; recommendation first; defaults taken, the developer's "no approval wait" rule)

| # | Question | Decision (default taken) | Alternatives |
|---|---|---|---|
| D1 | Margin size | **1/4 tile on each side** (body 1.5 by 1.5 tiles; 16 px along x and 8 px along y at the left and right corners, 8 px down at the top corner). A fraction of a tile, so it scales with the tile and is one constant, `Layout.BuildingInset`, in quarter-tile fixed point (the projection stays integer: 1 quarter tile = 16 px by 8 px). | 1/8 tile (8 by 4 px): too thin to read at zoom 0.5; 1/2 tile (body 1 by 1): too small to read floors and tags |
| D2 | Draw the ground lot | **Yes**: a flat `lot` polygon of the full 2 by 2 area, a slightly darker ground tone with a plain thin edge, under the body. It makes the margin read as the lot with the building standing on it, gives the stakes and hover a visible area, and is the same for every stage. | No lot (bare ground only; the margin would be invisible and the 2 by 2 would be a guess) |
| D3 | Hit and hover area | **The whole lot plus the body.** The lot is a polygon of the same object (kind `building`), so the existing topmost-polygon rule applies unchanged, and the mouse in the margin still names the building (a small target would be fiddly). | The body only (the margin shows the ground, but a click just beside a wall misses) |
| D4 | Stakes and agent | Stakes at the **lot corners** (a survey marks the plot, not the walls); the agent at the **lot's center** (same point as today); the cutaway follows the body. | Stakes at the body's corners |

D4, amended 2026-12-18: the lot's center is the spot of a lone agent only (005 FR-025).
| D5 | Which objects | **Feature buildings only**, as the developer said. The colony center and the offices (also 2 by 2) and the houses are unchanged; if the developer wants them inset too that is a follow-up in 004/014, which this change does not edit. | All 2 by 2 objects |
| D6 | Sprites | A sprite replaces a body part and its bounds follow the body; the lot is always a shape and has no `SpriteKey`. | A lot sprite key |
| D7 | Mockup | **No gating mockup.** The developer waived mockup approval. The first implementation task renders the `stages` fixture at the default margin to a candidate image so he can see it; the margin is one constant, so changing it is one line plus the candidates. | Wait for an approved mockup |

## History

- 2026-12-18: Built T090 to T093 (US7, Hodor, Red-Green): `RoofNumberDrawing.cs`; no number on a sprite roof (the game window draws no sprites); the finished building's flag moves to the back top corner. Tests changed: `NotByColorAloneTests` (the number is a name, left out of the signature), `Us4RealCutawayTests` (flag place; the closed-building hashes leave out the roof number, the finished one is re-taken), scene pins (building kind only). 30 golden tests are skipped by name with candidates in `Golden/candidates/`, three of them already skipped since 005 T066.
- 2026-12-18: Amended after the developer's decisions (documents only, not built): the feature number stenciled on each roof, style B (US7, FR-024, FR-025, SC-014, tasks T090 to T094); the lone-agent-at-center rule of FR-019 gives way to 005's spots when several agents are inside.
- 2026-12-16: Built T037-T089 (Hodor, Red-Green; one candidate render per image with all four changes). **Lot and inset** (T037-T053): a `lot` polygon first, the body on `Layout.BuildingBody` (`Layout.BuildingInset` = 1 quarter tile, `Layout.ProjectQuarter`, `Shapes.Inset`); the stale hatch follows the body, its STALE text does not move; `Palette.Lot`, `LotEdge`. T053: the first row is already at ty 8 (004 T081 merged), the clearance tests pass and the candidates are rendered on that layout (no separate `*.firstrow.png`). **Task tags removed** (T054-T061): `StageDrawing.TaskTags` deleted. **Real cutaway with the interior look** (T063-T088, built together; the 70 percent shade was never built): `BuildingDrawing.DrawOpen` (`CutawayDrawing.cs`), `Shapes.BackFaces`, `Face`, `BackWalls`, `BackStrips`; houses with a sleeper, occupied offices and the occupied colony center use the same helper. Choice taken: the colony center keeps its `Plaza`-shaded back walls when nobody is inside (otherwise SC-013, no interior color while nobody is inside, would fail in every scene, and every image would change); with someone inside it takes the panels, baseboard and trim. Tests changed (each with a comment naming the amendment): `Us1ColonyTests` sc.1, `Us1StagesTests` sc.1, `Us2ProgressTests` sc.4 (the body is inset), `Us1TagsTests` (rewritten), `Us9HoverTargetTests` (three read `back_wall`), `Us4CutawayRuleTests` sc.2, `SpriteSceneTests` (floor sprites read the closed 004-d; a closed outline case added); scene pins re-taken (only the building, house and colony-center kinds changed). Approved goldens that now differ, each skipped by name with its candidate in `Golden/candidates/` (43): alien-12-of-20, alien-3-open, alien-five-states, alien-floyd-at-site, alien-one-site, alien-three-sites, alien-two-sites, cutaway, farm, farm-deep-empty, farm-deep-stale, farm-deep-wrights-five, farm-five-buildings, farm-nine-buildings, height, hover-agent, hover-building, hover-colony-center, hover-data-core, hover-farm, hover-overlap, presence, progress, sample-sheet, size-1080x1920, size-1920x1080, size-3440x1440, size-800x600, sleeping-arrival-inside, sleeping-arrival-walking, sleeping-one, sprites, stages, stale, tentative, three-specs, ticker, workplaces-at-work, workplaces-fallback, workplaces-idle, wrights-five, wrights-one, wrights-three. The inset changes every image with a feature building, so T077's "expected unchanged" names that hold a building are on this list too; unchanged: empty and the desk images. The 11 beacon and panel candidates (their fixture has buildings) are re-rendered in place. No `Golden/*.png` edited. Owed to the developer (T052, T062, T080, T089; Picard promotes): the candidates; front walls removed completely (built) or a 4 px curb; the interior colors (G1) and panel seams (none); and two findings: (1) on screen the floor and back walls cover exactly the silhouette the front walls and roof covered, so hover over the old front-wall area still names the building (on the floor or a back wall); "the open air is not hit" holds only outside that silhouette; (2) a sleeper still lies at the eaves (`MapPlaces.HouseInside`, 005, unchanged as T071 says) while the house floor is now on the ground, so in `sleeping-*` the sleeper floats above the floor; lowering it is a 005 change.
- 2026-12-16: Amended after the developer's remark "Interior walls should look different than exterior walls." (Hodor amendment agent, docs only): the cutaway's back walls were a 70 percent shade of the outer wall colors, which reads as the same wall seen from behind. FR-023 and SC-013 are added: one concrete interior look for every cutaway, a pale warm panel family (`InteriorPanelLeft` #D8C4A0, `InteriorPanelRight` #C4B08C, edge `InteriorEdge` #6B5A40) with a baseboard (`InteriorBaseboard` #5A4632, 4 px) along the floor and a trim line (`InteriorTrim` #F3EAD6, 2 px) along the top, independent of the building's stage color; the exterior keeps its stage colors; floor kinds (solid, tentative dashed, outline) keep their rules. Feature buildings, houses, box and hexagon offices all get it through the one `Shapes.BackWalls` helper; the colony center's back walls change from `Plaza` shades to the panel colors, baseboard and trim (a one-line change in `ColonyCenterDrawing`; plaza floor and dashed line unchanged). The "70 percent of the outer wall colors" text in US4 sc.3, FR-008's amendment line, the DECIDED line, plan, research R14, data model, contract, style guide and tasks T068, T069, T071 is marked SUPERSEDED and kept. Tasks T081 to T089 added (Red-Green, Phase 12). The mockup board `Cutaway.dc.html` and `cutaway.png` are redrawn with the new look (Edge headless). The set of images that change is the same eleven candidates (the colony center appears in `presence`, `hover-agent` and `hover-colony-center`, already in the list). No source or test changed. Amber guess G1 now reads "pale interior panels, baseboard and trim".

- 2026-12-16: Amended after the developer's report "I think there is a bug where the cutaway cuts away the back walls, not the front walls." (Hodor amendment agent, docs only): confirmed in the code (`BuildingDrawing.Roof`, `AgentDrawing.House`, `WorkplaceDrawing.Office`): today a cutaway only replaces the roof by a dashed amber outline and keeps the two front walls (which hide the agent); the back walls are never drawn for a building, a house or an office. The colony center conforms (plaza floor, two `back_wall` polygons, dashed line, no front wall). US4 sc.3 (which waited for a mockup) is rewritten and sc.4 to sc.7 are added; FR-008 amended; FR-021, FR-022 and SC-012 added; SC-005 and SC-006 amended; edge cases added; the placeholder DECIDED line is marked SUPERSEDED (kept) and a new DECIDED line records the choices; plan section "Cutaway: back walls", research R14 (R3 and R7 marked), data-model and contract additions; tasks T018 to T021 marked superseded and T063 to T080 added (Red-Green, Phase 11). 004 FR-007 and FR-024 and 005 FR-003 and FR-018 describe the placeholder and are read as amended by FR-021 and FR-022; they are NOT edited (another agent is changing 005): the cross reference is here and in `docs/style-guide/buildings.md`. Images that change (candidates only): cutaway, hover-overlap, presence, hover-agent, hover-colony-center, sample-sheet, sleeping-one, sleeping-arrival-inside, workplaces-at-work, workplaces-fallback, workplaces-findings. No source or test changed. The mockup board `Cutaway.dc.html` and `cutaway.png` are in `docs/mockups/2026-12-16/` (concept, not golden images). Developer's second remark in the same report ("if at least one Hodor is awake, no Hodors should be sleeping") is about 005 sleeper presence, not drawing, and is not covered here.
- 2026-12-16: Created (Draft).
- 2026-12-16: Re-scope (below).
- 2026-12-16: Four open questions DECIDED by the developer's standing rule (golden candidates, In progress is cleared, placeholder cutaway until a mockup, tags T1 and T2 only). In progress.
- 2026-12-16: Built T001-T017 and T022-T032 (Hodor, branch `hodor/012-building-visuals`): at least one solid floor above 30 tasks; flat blueprint, hologram box, task tags, lit windows and roof flag; stakes and the blueprint grid from the status line; no cutaway on a blueprint or hologram; sprite sets (`MarsTown.Scene/Sprites`, `--sprites <folder>`). 004 tests changed: `Us1ColonyTests` sc.1 (blueprint flat) and `Us2ProgressTests` sc.2 (`floor_hologram`); 005's `FolderPresenceTests` welding test gives its feature a task so the building has a roof. Approved goldens whose render changed, each now a candidate in `tests/MarsTown.Game.Tests/Golden/candidates/` with its test skipped: three-specs, tentative, progress, cutaway, stale, ticker, sample-sheet, presence and farm (all re-rendered after the merge that moved the data core and approved the farm). New candidates: stages, height, sprites. Unchanged: empty and desk-*. No `Golden/*.png` edited. Owed: T018-T021 (real cutaway, needs a mockup), T033 (the developer approves each candidate).
- 2026-12-16: Amended (developer: "Make an amendment to remove that micro-feature") (Hodor amendment agent, docs only): the task tags T1 and T2 (FR-015, US1 sc.3, research R11, `StageDrawing.TaskTags`) are removed. What distinguishes a feature with tasks and none done from a plan-only feature is now its drawing: one outline floor per task (4 px each, up to 30) with a faint floor line at each boundary between floors (`floor_outline`, `floor_line`) under an outline `roof`, and its label shows the task count; a feature with a plan only is the low `floor_hologram` box of one floor with no floor lines and no task count. FR-015, US1 sc.3, A5, the data model's `Tags` fact and the contract's `task_tag` row are amended; the old DECIDED line is kept and marked superseded; research R13 and tasks T054 to T062 (Red-Green, after the inset tasks T037 to T052, not renumbered) are added. Images that change (candidates only): progress, cutaway, hover-overlap, stages, sprites. Style guide and its HTML mirror updated. The approved mockup board `stages.png` / `Stages.dc.html` still shows the tags; the board is history and is not redrawn, the style guide wins. No source or test changed. New tasks owed.
- 2026-12-16: Amended after the developer's words "The feature buildings are 2x2 and go all the way to the edge. I don't want them to go all the way to the edge" (Hodor amendment agent, docs only): added US6 (a lot with the body inset 1/4 tile), FR-017 to FR-020, SC-009 to SC-011, edge cases, decisions D1 to D7, plan section "Lot and inset (US6)", research R12, data-model and contract additions, tasks T037 to T052 (Red-Green), the style guide page and the list of images that change. Spec 012 owns building drawing (004 draws the body and keeps the 2 by 2 footprint as the object; 005, 006, 008 and 014 only restate it and are not edited). No source or test changed. New tasks owed.

### Re-scope (2026-12-16)

012 was written before 004 and 005 were built. Checked against the code and tests, these parts are already built and are dropped as work (they stay as regression coverage):

- Floors: solid, tentative (004 T043) and outline floors from the task counts, with the 30-floor cap and the scaled solid part above it (`SceneBuilder.Buildings.cs` `Floors`; `Us2ProgressTests` sc.1, sc.4; `Us1TentativeFloorsTests`).
- Faint floor lines, the placeholder height, the label with the true count, and the progress bar drawn from the model number (`Us2ProgressTests`; golden `progress.png`).
- The placeholder cutaway and the agent inside, with the 005 presence drawing (`Us3CutawayTests`; `PresenceSceneTests`; goldens `cutaway.png`, `presence.png`).
- Scenes as a pure function rebuilt from the model, so redraw and deletion work (`Us1ColonyTests` sc.3; `MapSessionTests`), and rendering to byte-stable images for golden comparison (`GoldenTests`, `PrimitiveRenderer`, `--render`).
- The whole planned library `MarsTown.Visuals` (BuildingView, BuildingViewFactory, BuildingPainter, display list, ColonyJsonReader): dropped, because `ColonyReader`, `FeatureView`, `SceneBuilder` and `Primitive` do the same work. Reasons in plan.md.

What remains: the minimum of one solid floor above 30 tasks; the flat blueprint and the hologram stage drawings; task tags; lit windows and the roof flag on a finished building; survey stakes from the status line; the cutaway only on a building with a roof (and the real drawing once a mockup exists); and the sprite pipeline. Dependencies now include 005 and 004 T043.
- 2026-12-16: two developer layout decisions, one change set (004 T081, T082): "The feature buildings should move +2 in the ty direction to allow more whitespace between those buildings and the Office Buildings" and "Colony center should be at 0,2 and the offices should move in the tx direction". In Watney coordinates: the first building row moves from ty 6 to ty 8 (`Layout.BuildingFirstY` 8; buildings at (3, 8) in rows of four at pitch 3); the first alien site, level with it, from (15, 6) to (15, 8); the colony center (2 by 2) from the proposed (-2, 0) to (0, 2); the audit office from (0, 2) to (4, 2) and the review office from (4, 2) to (8, 2) (the same 2-tile gap, +4 tx each); the farm (tx -6 to -3, top ty 4), the data core (0, 0) and the house row (ty 0) stay; the farm's depth becomes max(4, 3 x rows + 3). Effects here: each lot moves down 2 tiles with its building, the inset (a quarter tile inside the 2 by 2 lot) and the lot clearances are unchanged (more ground to the offices, which also move, and to the farm's top); nothing in the drawing rules changes. Owed: T053.
