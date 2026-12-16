# Feature Specification: Building Visuals

**Feature Directory**: `specs/012-building-visuals`

**Created**: 2026-12-16

**Status**: Draft

**Input**: Vision feature 12, "Building visuals" (`docs/MarsTown_Vision.md`). Approved concept mockup (sample data): https://claude.ai/artifact/DkUBT8DPP9PqUoTWC9ccbs

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Read a feature's stage from its building (Priority: P1)

The developer looks at a feature's building and knows its stage without reading text. A spec only is a flat blueprint overlay. A feature with a plan is a 3D hologram. With tasks it is an annotated hologram. Once work is in progress it becomes solid and takes form. A finished building also shows a flag on its roof. Each stage looks clearly different, in shape or texture and not only color.

**Why this priority**: Showing progress at a glance is the heart of the game.

**Independent Test**: Fixture repo with four features, one at each stage; a golden image of the scene and the expected colony JSON giving each building's stage.

**Acceptance Scenarios**:

1. **Given** a feature that has only a spec, **When** the colony is drawn, **Then** it shows as a flat blueprint overlay.
2. **Given** a feature that has a plan and no tasks, **When** drawn, **Then** it shows as a 3D hologram at the low placeholder height.
3. **Given** a feature with tasks and none done, **When** drawn, **Then** it shows as an annotated hologram.
4. **Given** a feature with at least one task done, **When** drawn, **Then** it is partly solid.
5. **Given** a feature with all tasks done, **When** drawn, **Then** it is fully solid with no wireframe above it, and a flag shows on its roof.
6. **Given** a feature with some tasks done but not all, **When** drawn, **Then** no flag shows on its roof.
7. **Given** a feature whose last task becomes done, **When** drawn, **Then** the flag appears in the next draw, and the golden images for finished and in-progress buildings differ.

---

### User Story 2 - Height shows the number of tasks (Priority: P1)

A building's height is its number of tasks, up to a cap of 30 floors. The solid part is the completed tasks and the wireframe above it is the remaining tasks. A faint line marks each task's floor. A progress bar also shows completion. Before tasks exist the building has a low placeholder height.

**Why this priority**: Height is the main measure the developer reads.

**Independent Test**: Fixture features with 0, 5 of 10, 10 of 10, 30 and 40 tasks; compare derived heights and golden images.

**Acceptance Scenarios**:

1. **Given** a feature with no tasks, **When** drawn, **Then** it has the placeholder height and no task floors.
2. **Given** a feature with 10 tasks and 4 done, **When** drawn, **Then** the solid part is 4 floors high, the wireframe adds 6 floors, and 10 faint floor lines are visible.
3. **Given** the same feature, **When** a task is completed, **Then** the solid part grows by one floor and the wireframe shrinks by one, and the progress bar shows 50%.
4. **Given** a feature with more tasks than another, both at or under 30 tasks, **When** both are drawn, **Then** it is taller.
5. **Given** a feature whose task list changes (a task added), **When** drawn, **Then** the height changes to match.
6. **Given** a feature with 40 tasks and 12 done, **When** drawn, **Then** the building is 30 floors high, the label shows the true count of 40 tasks, and no floors are drawn beyond 30.
7. **Given** a feature with exactly 30 tasks, **When** drawn, **Then** it is 30 floors high with one floor per task.

---

### User Story 3 - See which specs are cleared for construction (Priority: P1)

A Draft spec and a Planned spec look different. Planned means the developer approved it as ready to build; it is shown by survey stakes ("cleared for construction"). Only the developer marks a spec Planned; the picture always follows the spec's status line (the file is the final authority, see feature 3) and never decides it. The stakes disappear when the last task is done.

**Why this priority**: The developer needs to see which specs they approved and which await their decision.

**Independent Test**: Fixture with a Draft and a Planned spec; expect stakes only on the Planned one; a status line set by a non-developer is still drawn as written.

**Acceptance Scenarios**:

1. **Given** a spec whose status is Draft, **When** drawn, **Then** it has no survey stakes.
2. **Given** a spec whose status is Planned, **When** drawn, **Then** it shows survey stakes at its blueprint.
3. **Given** a Planned spec that moves on to plan, tasks and building, **When** drawn, **Then** the stakes remain until the last task is done.
4. **Given** a Planned spec whose last task becomes done, **When** drawn, **Then** the stakes are gone and the roof flag shows.
5. **Given** a non-developer sets the status line to Planned in the file, **When** the colony is derived, **Then** the picture shows the stakes, following the status line; the colony model flags the change as not made by the developer (features 3 and 6), and the visuals do not decide it.

---

### User Story 4 - See the agent inside the building (Priority: P2)

When an agent is inside a building, the roof cuts away so the agent is visible. When the agent leaves, the roof closes. The cutaway replaces the placeholder from feature 4.

**Why this priority**: Agents at work are the other half of the picture.

**Independent Test**: Event script with Hodor at a building then leaving; golden images with the roof on and cut away.

**Acceptance Scenarios**:

1. **Given** Hodor is working at a solid building, **When** drawn, **Then** the roof is cut away and Hodor is visible inside.
2. **Given** two buildings, one with an agent and one without, **When** drawn, **Then** only the first has a cutaway.
3. **Given** Hodor's report expires, **When** drawn, **Then** the roof is whole again.
4. **Given** an agent at a blueprint or hologram stage, **When** drawn, **Then** the agent is visible without a cutaway.

---

### User Story 5 - Replace placeholders with real art without changing the model (Priority: P3)

The MVP draws shapes by code with no asset files. This feature adds the pipeline that lets proper sprites replace those shapes, building by building and stage by stage, without changing how the colony is derived. The developer can compare the real game with the approved mockup through golden images.

**Why this priority**: It makes later polish possible; the earlier stories work with shapes.

**Independent Test**: Render a scene with shapes and with a sprite set; the colony JSON is identical and both match their golden images.

**Acceptance Scenarios**:

1. **Given** a sprite set for a stage, **When** drawn, **Then** it replaces the shape for that stage only.
2. **Given** a missing sprite, **When** drawn, **Then** the shape is used as a fallback.
3. **Given** the same colony, **When** drawn with and without sprites, **Then** the derived colony is identical.

---

### Edge Cases

- A very large number of tasks: height stops at 30 floors, the label shows the true count, and the floor lines stay readable.
- A feature with spec status Planned but no plan: stakes and blueprint.
- A feature with all tasks done and status Planned: no stakes, a roof flag.
- A tasks file with zero tasks: placeholder height, as before tasks.
- More tasks done than exist (a malformed list): drawn as fully solid with the flag; an anomaly note appears in the ticker.
- A feature that is deleted: its building disappears.
- Two features sharing a number: both are drawn; the clash is noted.
- A building with an agent and a progress of 0: the roof is cut away over a wireframe.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The system MUST draw each feature at the stage shown by its files: blueprint (spec only), hologram (plan), annotated hologram (tasks), solid (in progress), with the stages distinguishable without color.
- **FR-002**: A building's height MUST equal its number of tasks (in floors), up to a cap of 30 floors; the solid part MUST equal the completed tasks and the wireframe above it MUST equal the remaining tasks. Above 30 tasks the height stays at 30 floors and the label shows the true task count.
- **FR-003**: Before tasks exist, a building MUST have a low placeholder height.
- **FR-004**: A faint line MUST mark each task's floor.
- **FR-005**: A progress bar MUST show completion as the number the colony model supplies; the visuals MUST NOT compute progress themselves.
- **FR-006**: A Planned spec MUST show survey stakes until its last task is done; a Draft spec MUST NOT.
- **FR-007**: The picture MUST always follow the spec's status line as the colony model supplies it; the visuals never decide or reject a status.
- **FR-008**: When an agent is inside a building, its roof MUST cut away to show the agent; otherwise the roof MUST be closed.
- **FR-009**: Buildings MUST be labeled with the feature number and name.
- **FR-010**: A sprite pipeline MUST let sprites replace shapes per stage, with a shape fallback, and MUST NOT change the derived colony.
- **FR-011**: Scenes MUST render to an image in tests so the game can be compared with approved golden images and the mockup.
- **FR-012**: A building MUST be redrawn when its spec, plan, tasks or status changes.
- **FR-013**: Heights of buildings with more than 30 tasks MUST be capped at 30 floors, with the true count in the label, so no building leaves the map or hides others.
- **FR-014**: A building with all tasks done MUST show a flag on its roof, so a finished building looks different from one in progress; a building with tasks remaining MUST NOT show it.

### Key Entities

- **Building**: the picture of one feature: stage, height in floors, solid floors, wireframe floors, stakes (yes/no), roof flag (yes/no), roof state (closed/cutaway), label.
- **Stage**: blueprint, hologram, annotated hologram or solid.
- **Floor line**: the faint mark of one task.
- **Sprite set**: optional images for a stage of a building, with a shape fallback.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: The developer names the stage of each building correctly from the picture alone in a review of the sample scene.
- **SC-002**: For every fixture of up to 30 tasks, the count of drawn floors equals the number of tasks, and the solid floors equal the done count; above 30 tasks, 30 floors are drawn and the label shows the true count.
- **SC-003**: Completing one task changes the picture by exactly one floor in the next draw.
- **SC-004**: Planned and Draft specs are distinguishable in 100% of fixtures.
- **SC-005**: A cutaway appears if and only if an agent is inside.
- **SC-006**: Golden images match for the four stages, stakes, floor lines, roof flag, roof cutaway, the 30-floor cap and a sprite fallback.
- **SC-007**: Swapping shapes for sprites changes no colony JSON.

## Dependencies

- Feature 3, Colony model: stages, task counts, progress number, status, actors and permissions.
- Feature 4, Map, UI shell and Watney's data core: the map, labeled shapes, progress bar and roof cutaway placeholder.
- Feature 5, Agent presence: where agents are, for the cutaway.
- Feature 6, Colony center desk: Mark Planned (the developer's way to make a spec Planned; the file's status line is the final authority).
- Feature 8, Farm and sols: shares the same sprite and golden-image pipeline (not required to build).

## Assumptions

- The approved mockup is a concept with sample data; the style guide (`docs/style-guide/`) is the definitive description of how it looks once written, and it wins over the mockup.
- "In progress" means at least one task is done (the tasks file has no in-progress marker, so "underway" is not drawn); "solid fully" means all tasks done. See the question below.
- The stage of a feature comes from which speckit files it has (spec, plan, tasks) and the task list; it is not a stored field.
- The faint line per task and the wireframe are drawn by code in the MVP; no asset files.
- The UI technology is chosen in feature 4 and its plan; this spec does not depend on it.
- The progress bar stays beside the building as the MVP; it is drawn from the model number.
- Survey stakes also appear on a Planned feature that has moved to later stages, until its last task is done.

### Open Questions

- QUESTION: the data source for "underway" is not decided, because the tasks file has no in-progress marker. Recommendation: draw only done and not done (solid when at least one task is done); add an underway state only if feature 3 adds a marker or an agent report names the task.
- DECIDED: a fixed floor height up to 30 tasks; above that the height stops at 30 floors and the label shows the true count
- DECIDED: the stakes disappear when the last task is done
- DECIDED: a finished building shows a flag on the roof, so done looks different from in progress
