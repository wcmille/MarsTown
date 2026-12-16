# Feature Specification: Building Visuals

**Feature Directory**: `specs/012-building-visuals`

**Created**: 2026-12-16

**Status**: In progress (2026-12-16)

**Input**: Vision feature 12, "Building visuals" (`docs/MarsTown_Vision.md`). Approved concept mockup (sample data): https://claude.ai/artifact/DkUBT8DPP9PqUoTWC9ccbs and the boards in [docs/mockups/](../../docs/mockups/README.md) (boards in `2026-12-16/`) (`stages.png` is this feature's board; `agents.png` shows the roof cut away).

**Scope (re-scoped 2026-12-16)**: this feature was written before feature 004 was built. 004 (`src/MarsTown.Scene`) and 005 already draw the labeled building, its floors (solid, tentative and outline), the faint floor lines, the 30-floor cap, the progress bar, the stale mark, the agent inside and a cutaway placeholder, and they render scenes to golden images. This feature now covers only what is missing, as an extension of `MarsTown.Scene` (and `MarsTown.Game` for sprites). It adds no second drawing path and no new library. The audit with evidence is in [research.md](research.md) R0 and the summary is in History below.

## User Scenarios & Testing *(mandatory)*

Scenarios that 004 already builds and tests are listed once under "Already built" in each story and are not repeated as work; they stay true and stay covered by 004's tests and golden images.

### User Story 1 - Read a feature's stage from its building (Priority: P1)

The developer looks at a feature's building and knows its stage without reading text. A spec only is a flat blueprint overlay. A feature with a plan is a low 3D hologram. With tasks it is an annotated hologram with task tags. Once work is in progress it becomes solid and takes form. A finished building also shows lit windows and a flag on its roof. Each stage looks clearly different, in shape or texture and not only color.

**Why this priority**: Showing progress at a glance is the heart of the game.

**Independent Test**: A fixture colony with six features, one per picture of `stages.png` (Draft blueprint, Planned blueprint, plan only, tasks none done, in progress, done); scene tests on the primitives and a golden candidate image.

**Already built (004, evidence in research R0)**: solid floors for done tasks and an outline for the rest (US1 sc.4 and part of sc.3, `Us2ProgressTests`); the annotated hologram's outline floors when nothing is done (`progress.json`, 0 of 10); a low placeholder box before tasks exist (`Us1ColonyTests` sc.1).

**Acceptance Scenarios (remaining)**:

1. **Given** a feature whose stage is `blueprint` (spec only, no tasks), **When** drawn, **Then** it shows as a flat overlay on the ground with a dashed edge and no walls, no roof and no floors.
2. **Given** a feature whose stage is `hologram` (a plan, no tasks yet), **When** drawn, **Then** it shows as a low box of one outline floor with a plain (not dashed) edge. A feature with no tasks and a missing or unrecognized stage is drawn the same way as the hologram.
3. **Given** a feature with tasks and none done, **When** drawn, **Then** its outline floors carry task tags (T1, T2 on the lowest two floors, as the mockup shows), so it differs from a feature with a plan only.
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

A Draft spec and a Planned spec look different. Planned means the developer approved it as ready to build; it is shown by survey stakes ("cleared for construction"): a stake with a small flag at each corner of the footprint, and a grid on a flat blueprint. Only the developer marks a spec Planned; the picture always follows the spec's status line as the colony model supplies it (the file is the final authority, see feature 3) and never decides it. The stakes disappear when the last task is done.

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

When an agent is inside a building, the roof cuts away so the agent is visible. When the agent leaves, the roof closes. 004 draws a placeholder cutaway on every building with an agent inside (a dashed roof outline), and 005 reuses it for working agents. This story fixes the rule and, once a mockup exists, replaces the placeholder with the real drawing.

**Why this priority**: Agents at work are the other half of the picture.

**Independent Test**: Scene tests with an agent at a building of each stage, with and without; a golden candidate image for the real cutaway after its mockup is approved.

**Already built (004, 005)**: Hodor at a building with tasks gives a cutaway and the agent figure inside it, and the other buildings keep their roofs (`Us3CutawayTests` sc.1, sc.2); the agent is drawn after the building; an expired or elsewhere agent is not inside (`Us3CutawayTests`, 005's `PresenceSceneTests`); golden `cutaway.png`.

**Acceptance Scenarios (remaining)**:

1. **Given** an agent inside a building at the blueprint or hologram stage, **When** drawn, **Then** the agent is visible with no cutaway (there is no roof to cut).
2. **Given** an agent inside a building at the annotated hologram or solid stage, **When** drawn, **Then** the roof is cut away (004's placeholder until the real drawing exists) and the agent is visible; with progress 0 this is a cutaway over an outline.
3. **Given** the developer has approved a mockup of the real cutaway, **When** drawn, **Then** a solid building's roof is cut away as that mockup shows, in place of the dashed placeholder. Until then the placeholder stays and this scenario is not built.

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

### Edge Cases

- A very large number of tasks: height stops at 30 floors, the label shows the true count, and the floor lines stay readable (built in 004).
- A feature with spec status Planned but no plan: stakes on the blueprint, with the grid.
- A feature with all tasks done and status Planned: no stakes, a roof flag.
- A tasks file with zero tasks: placeholder height, as before tasks, drawn as the model's stage says.
- A feature that is deleted: its building disappears (the scene is rebuilt from the model, built in 004).
- A building with an agent and a progress of 0: the roof is cut away over an outline floors (annotated hologram).
- A feature with tasks all merged done is finished only when the merged done count equals the total; tentative floors never count.
- A feature whose stage disagrees with its counts (for example stage `solid` with no done tasks): the floors follow the counts as in 004; the stage only picks blueprint or hologram for a feature with no tasks.

## Requirements *(mandatory)*

### Functional Requirements

Each line says whether it is built. "Built" requirements stay as regression coverage only.

- **FR-001**: The system MUST draw each feature at the stage shown by its files: blueprint (spec only), hologram (plan), annotated hologram (tasks), solid (in progress), with the stages distinguishable without color. *Partly built: solid and outline floors exist; the blueprint, the hologram, the task tags and the finished look do not.*
- **FR-002**: A building's height MUST equal its number of tasks (in floors), up to a cap of 30; the solid part MUST equal the completed tasks and the outline above it the remaining tasks; above 30 tasks the height stays at 30 and the label shows the true count; the solid part above 30 tasks is 30 x done / total rounded down, at least 1 once a task is done and at most 29 until all are done. *Built, except the minimum of 1 solid floor (US2 sc.1).*
- **FR-003**: Before tasks exist, a building MUST have a low placeholder height, except a blueprint, which is flat. *Built as a low box for every no-task feature; the flat blueprint is not built (US1 sc.1, sc.2).*
- **FR-004**: A faint line MUST mark each task's floor. *Built: a faint line on both walls at every boundary between two floors (`Us2ProgressTests` sc.1); the top edge is the roof.*
- **FR-005**: A progress bar MUST show completion as the number the colony model supplies; the scene MUST NOT compute progress itself. *Built (`The_bar_draws_the_progress_from_the_model_even_when_it_disagrees_with_the_counts`).*
- **FR-006**: A Planned spec MUST show survey stakes until its last task is done; a Draft spec MUST NOT. *Not built.*
- **FR-007**: The picture MUST always follow the spec's status line as the colony model supplies it; the scene never decides or rejects a status. *Not built (the status is read and never drawn).*
- **FR-008**: When an agent is inside a building that has a roof (annotated hologram or solid), its roof MUST cut away to show the agent; otherwise the roof MUST be closed; a blueprint or hologram has no cutaway. *Partly built: the placeholder cutaway is drawn for every building with an agent, including a blueprint or hologram; the stage rule and the real drawing are not built.*
- **FR-009**: Buildings MUST be labeled with the feature number and name. *Built (004: `001 Alpha`, shortened when long, with the task count after a dot).*
- **FR-010**: A sprite pipeline MUST let sprites replace shapes, with a shape fallback, and MUST NOT change the derived colony. *Not built.*
- **FR-011**: Scenes MUST render to an image in tests so the game can be compared with approved golden images and the mockup. *Built (004 `--render`, `GoldenTests`).*
- **FR-012**: A building MUST be redrawn when its spec, plan, tasks or status changes. *Built for the redraw (004 rebuilds the scene from the model every 2 seconds and on focus, `MapSessionTests`); a status change needs the stakes (FR-006).*
- **FR-013**: Heights of buildings with more than 30 tasks MUST be capped at 30 floors, with the true count in the label. *Built (`Us2ProgressTests` sc.4).*
- **FR-014**: A building with all tasks done MUST show lit windows and a flag on its roof, so a finished building looks different from one in progress; a building with tasks remaining MUST NOT show them. *Not built.*
- **FR-015**: A building at the annotated hologram stage (tasks, none done) MUST show task tags on its wall, so it differs from the plain hologram. *Not built (new in this re-scope: `stages.png` shows it).*
- **FR-016**: This feature MUST add no second drawing path: every new element is drawn by `MarsTown.Scene` through the same primitives, with a part name, so the sample sheet, the hover and the golden images see it. *New.*

### Key Entities

- **Building**: the picture of one feature, built by `SceneBuilder` from a `FeatureView`: stage, floors (solid, tentative, outline), stakes (yes/no), roof flag and windows (yes/no), roof state (closed or cutaway), label. No new class holds these; they are decided in `SceneBuilder` from the view.
- **Stage**: blueprint, hologram, annotated hologram or solid, as the model's `stage` field.
- **Sprite set**: optional images that replace shapes, with a shape fallback (US5).

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: The developer names the stage of each building correctly from the picture alone in a review of the stages golden image.
- **SC-002**: For every fixture of up to 30 tasks, the count of drawn floors equals the number of tasks, and the solid floors equal the done count; above 30 tasks, 30 floors are drawn, the label shows the true count, and the solid floors are at least 1 once a task is done. *Built except the minimum.*
- **SC-003**: Completing one task changes the picture by exactly one floor in the next draw. *Built for up to 30 tasks.*
- **SC-004**: Planned and Draft specs are distinguishable in 100% of fixtures. *Not built.*
- **SC-005**: On a building that has a roof (annotated hologram or solid), a cutaway appears if and only if an agent is inside; on a blueprint or hologram there is no cutaway. *Partly built.*
- **SC-006**: Golden images match for the six stages, stakes, floor lines, roof flag, windows, roof cutaway, the 30-floor cap and a sprite fallback. *Floor lines, the cap and the placeholder cutaway are in 004's approved goldens; the rest are new candidates that wait for the developer's approval.*
- **SC-007**: Swapping shapes for sprites changes no colony view and, with no sprite set, no primitive. *Not built.*
- **SC-008**: No image in `tests/MarsTown.Game.Tests/Golden/` is edited by this feature. A golden whose picture changes keeps its approved file and gets a candidate in `Golden/candidates/` until the developer approves it. *New.*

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
- The faint line per task, the stakes, the flag, the windows, the tags and the outline are drawn by code in the MVP; no asset files (004 FR-013). The sprite pipeline is the only part that reads image files, and only from a folder the developer names.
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
- DECIDED (2026-12-16, developer's standing rule): the real roof cutaway for a solid building has no mockup (`agents.png` shows only an unfinished building with an open top). Decision: this feature fixes the rule now (US4 sc.1, sc.2) and keeps 004's dashed placeholder as the cutaway; the real drawing (US4 sc.3, T018-T021) waits for a new mockup that the developer approves.
- DECIDED (2026-12-16, developer's standing rule): task tags are T1 and T2 only, on the lowest two floors, as the mockup shows (research R11).

## History

- 2026-12-16: Created (Draft).
- 2026-12-16: Re-scope (below).
- 2026-12-16: Four open questions DECIDED by the developer's standing rule (golden candidates, In progress is cleared, placeholder cutaway until a mockup, tags T1 and T2 only). In progress.
- 2026-12-16: Built T001-T017 and T022-T032 (Hodor, branch `hodor/012-building-visuals`): at least one solid floor above 30 tasks; flat blueprint, hologram box, task tags, lit windows and roof flag; stakes and the blueprint grid from the status line; no cutaway on a blueprint or hologram; sprite sets (`MarsTown.Scene/Sprites`, `--sprites <folder>`). 004 tests changed: `Us1ColonyTests` sc.1 (blueprint flat) and `Us2ProgressTests` sc.2 (`floor_hologram`); 005's `FolderPresenceTests` welding test gives its feature a task so the building has a roof. Approved goldens whose render changed, each now a candidate in `tests/MarsTown.Game.Tests/Golden/candidates/` with its test skipped: three-specs, tentative, progress, cutaway, stale, ticker, sample-sheet, presence and farm (all re-rendered after the merge that moved the data core and approved the farm). New candidates: stages, height, sprites. Unchanged: empty and desk-*. No `Golden/*.png` edited. Owed: T018-T021 (real cutaway, needs a mockup), T033 (the developer approves each candidate).

### Re-scope (2026-12-16)

012 was written before 004 and 005 were built. Checked against the code and tests, these parts are already built and are dropped as work (they stay as regression coverage):

- Floors: solid, tentative (004 T043) and outline floors from the task counts, with the 30-floor cap and the scaled solid part above it (`SceneBuilder.Buildings.cs` `Floors`; `Us2ProgressTests` sc.1, sc.4; `Us1TentativeFloorsTests`).
- Faint floor lines, the placeholder height, the label with the true count, and the progress bar drawn from the model number (`Us2ProgressTests`; golden `progress.png`).
- The placeholder cutaway and the agent inside, with the 005 presence drawing (`Us3CutawayTests`; `PresenceSceneTests`; goldens `cutaway.png`, `presence.png`).
- Scenes as a pure function rebuilt from the model, so redraw and deletion work (`Us1ColonyTests` sc.3; `MapSessionTests`), and rendering to byte-stable images for golden comparison (`GoldenTests`, `PrimitiveRenderer`, `--render`).
- The whole planned library `MarsTown.Visuals` (BuildingView, BuildingViewFactory, BuildingPainter, display list, ColonyJsonReader): dropped, because `ColonyReader`, `FeatureView`, `SceneBuilder` and `Primitive` do the same work. Reasons in plan.md.

What remains: the minimum of one solid floor above 30 tasks; the flat blueprint and the hologram stage drawings; task tags; lit windows and the roof flag on a finished building; survey stakes from the status line; the cutaway only on a building with a roof (and the real drawing once a mockup exists); and the sprite pipeline. Dependencies now include 005 and 004 T043.
