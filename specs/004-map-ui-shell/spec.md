# Feature Specification: Map, UI Shell and Watney's Data Core

**Feature Number**: 004 (feature 4 of 14 in the vision)

**Created**: 2026-12-16

**Status**: Done (2026-12-16): built; accepted by the developer 2026-12-16

**Depends on**: 003 Colony model (required); 002 Colony store (through the model); 001 Documentation trees (the style guide, once written, defines the final look)

**Input**: User description: "The developer sees the colony as an isometric map of labeled shapes, derived read-only from the headless colony model: buildings for features, a house per agent, a progress bar, a roof cutaway placeholder, stale and missing data, a messages ticker with templated narration, Watney's data core, and a sample sheet of every map-object kind."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - See the colony of my project (Priority: P1)

The developer opens MarsTown on a project folder and sees the colony as an isometric map. Each feature (spec) is a labeled building. Each named agent has a labeled house. Watney's data core is on the map from the start. The map shows what the colony model says and nothing else.

**Why this priority**: This is the first time the developer sees the game. Every later feature adds something to this map.

**Independent Test**: Build a fixture repo with a few specs and agent definition files, take the colony from the headless model, render the scene to an image, and compare with the approved golden image. No agents need to be running.

**Acceptance Scenarios**:

1. **Given** a fixture repo with three specs and no tasks, **When** the map is shown, **Then** three labeled buildings appear, each at the low placeholder height, plus the data core.
2. **Given** a fixture repo whose agent definition files name Hodor, Floyd and Carol, **When** the map is shown, **Then** one labeled house exists per agent and no house exists for Watney.
3. **Given** the same colony JSON from the model, **When** the scene is rendered twice, **Then** the two images are identical.
4. **Given** the MarsTown repo itself, **When** the developer opens it, **Then** the map shows MarsTown's own specs as buildings.

---

### User Story 2 - Read progress at a glance (Priority: P1)

Each building shows how far construction has come. A progress bar shows the construction progress number the model provides. A building with tasks is taller than one without. The part for completed tasks is drawn solid and the part for remaining tasks is drawn as an outline above it, with a faint line for each task's floor.

**Why this priority**: Showing progress is the purpose of the game.

**Independent Test**: Colony JSON with a feature at 0, some and all tasks done; compare the progress bar values and golden images.

**Acceptance Scenarios**:

1. **Given** a feature with 10 tasks and 4 done, **When** the map is shown, **Then** the bar shows 40 percent, the solid part is 4 floors and the outline above is 6 floors.
2. **Given** a feature with no tasks, **When** the map is shown, **Then** the building has the placeholder height and the bar shows no progress.
3. **Given** a feature whose tasks are all done, **When** the map is shown, **Then** the bar is full and no outline remains.
4. **Given** a feature with 40 tasks and 10 done, **When** the map is shown, **Then** the building is 30 floors high, its label shows 40 tasks, and the bar shows 25 percent.

---

### User Story 3 - See where an agent is working (Priority: P2)

When the model says an agent is inside a building, the roof of that building is cut away (a placeholder: the roof is hidden or drawn open) and the agent is visible inside. The real cutaway and the walking animation come in later features; here only the placeholder exists.

**Why this priority**: It proves the map can show an agent at a place. Agent reports themselves arrive in feature 005.

**Independent Test**: Colony JSON that puts Hodor at one feature building; golden image shows that building with the cutaway and Hodor inside, the other buildings roofed.

**Acceptance Scenarios**:

1. **Given** Hodor is at feature building A, **When** the map is shown, **Then** A shows the cutaway placeholder with Hodor inside and the other buildings keep their roofs.
2. **Given** no agent is at any building, **When** the map is shown, **Then** every building keeps its roof and each agent is shown in or at its house.

---

### User Story 4 - Missing and stale data are not errors (Priority: P2)

A folder with a `specs/` directory but no colony data shows an empty colony, not an error. If part of the data is old (for example a stale report), the matching part of the map is marked stale.

**Why this priority**: The game opens any project folder, so empty and half-filled folders are normal.

**Independent Test**: Fixture repos with no specs, no database, and a database marked stale; check the model output and the rendered image.

**Acceptance Scenarios**:

1. **Given** a folder with a `specs/` directory containing no specs and no database, **When** the game opens it, **Then** the map shows only the data core and the ticker says the colony is empty; no error appears.
2. **Given** colony JSON that marks a section stale, **When** the map is shown, **Then** that section is drawn with a stale mark that does not depend on color alone.
3. **Given** a folder without a `specs/` directory, **When** the developer opens it, **Then** the game says plainly that this is not a project folder it can show, and changes nothing.

---

### User Story 5 - Follow events in the ticker (Priority: P2)

A messages ticker shows what is happening, one line per event, written from templates filled in from the data. It needs no Claude session. Each line says who acted: the commander (the developer), Watney, or a named agent. When a developer-only action is refused, the line shows Watney declining.

**Why this priority**: The ticker is how the developer follows activity without watching the map.

**Independent Test**: Run an event script in the scenario harness; check the ticker lines against the expected text.

**Acceptance Scenarios**:

1. **Given** an event "Hodor reports starting feature 004", **When** the ticker updates, **Then** a line names Hodor and feature 004 from the template.
2. **Given** an agent attempts a developer-only action and the model refuses it, **When** the ticker updates, **Then** a line shows Watney declining and names the action.
3. **Given** the developer performs an action, **When** the ticker updates, **Then** the line shows it came from the commander.
4. **Given** the database holds a line written by Watney for an event, **When** the ticker updates, **Then** that line is shown in place of the template.

---

### User Story 6 - Approve the look with the sample sheet (Priority: P3)

The developer can show a sample sheet: every map-object kind (feature building at each stage the model has, house, data core, agent, progress bar, stale mark, roof cutaway placeholder) drawn once with sample data, to compare with the approved mockup and approve before the look is built on.

**Why this priority**: The graphics are shapes drawn by code. The developer must approve them before later features build on them.

**Independent Test**: The sheet is rendered to an image; every map-object kind the model defines appears on it (a test checks the list is complete); the developer approves the image.

**Acceptance Scenarios**:

1. **Given** the model defines N map-object kinds, **When** the sample sheet is rendered, **Then** it shows all N, each labeled with its kind name.
2. **Given** a new kind is added to the model without a drawing, **When** the tests run, **Then** a test fails naming the kind.
3. **Given** the developer has approved the sheet and the approved image is stored as the golden image, **When** a drawing changes so that the sheet differs from it, **Then** the scene tests fail until the developer approves and stores a new image.

---

### Edge Cases

- A spec name too long for its label: the label is shortened.
- A feature with more than 30 tasks is drawn 30 floors high and its label shows the true task count (see FR-003).
- Two buildings or houses with the same label: both are shown and told apart (for example by number).
- An agent definition file that is malformed: the house is shown as unreadable and the ticker says so; the other houses are not affected.
- The model reports an object kind the map has no drawing for: a plain placeholder shape with its kind name is drawn, and a test fails.
- Color-blind developer: state is never shown by color alone.
- The folder changes while the game is open: the map follows the model's next update; it never keeps its own copy of state.

## History

- 2026-12-16: Planned.
- 2026-12-16: Feature 012 changes what FR-002 draws: a spec-only (blueprint) building is now flat, a no-task building with a plan is a hologram box (`floor_hologram`), and the placeholder cutaway is drawn only on a building with tasks. 012 T009 updated `Us1ColonyTests` sc.1 and `Us2ProgressTests` sc.2 to match. FR-013 still holds: no asset files are in the repo; 012's sprites are read only from a folder outside it (`--sprites`). The approved goldens are unchanged; their new renders wait in `Golden/candidates/` (012 T032).
- 2026-12-16: Watney's data core moved into the first spot of the house row and the houses one spot along (developer decision, docs/style-guide/map.md). Nine approved goldens change; the old images and tests are kept, the tests skipped by name, and the new renders wait in tests/MarsTown.Game.Tests/Golden/candidates/*.moved.png for approval.
- 2026-12-16: T043 built (developer decision): floors an agent reports before the merge are tentative (dashed outline, no fill, dashed floor lines; label done/total with the reported count in brackets). Approved goldens unchanged; new candidate tests/MarsTown.Game.Tests/Golden/candidates/tentative.png awaits approval.
- 2026-12-16: Built. T040 (window reads the model over 003's StoreReader and the ticker from the store's history, read-only; end-to-end scenarios), T041 (no assets, a test per scenario, not by color alone) and T042 (quickstart run) done. Owed: developer acceptance.
- 2026-12-16: the developer approved the seven golden images (three-specs, progress, cutaway, empty, stale, ticker, sample-sheet); they are in tests/MarsTown.Game.Tests/Golden/ and their tests run. T017, T021, T024, T027, T031 and T035 done.
- 2026-12-16: T039 done with the developer's decisions: no stale houses outside a git repository; a nameless agent file marks that agent's own house unreadable.
- 2026-12-16: T028-T038 built: ticker, ticker strip and --events, sample sheet and --render-sheet, camera, hover, window loop (marstown-game <folder>). T039 re-check against 003's output found two differences for decision.
- 2026-12-16: In progress. Headless render proof done (MonoGame DesktopGL hidden window, byte-stable PNGs). Scene library, renderer and the --render command built for US1 to US4 (T001-T016, T018-T020, T022-T023, T025-T026); five golden candidates in tests/MarsTown.Game.Tests/Golden/candidates/ await approval.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The game MUST show the colony as an isometric map, derived only from the headless colony model (003). The map keeps no private state.
- **FR-002**: Every feature (spec) MUST appear as a labeled building. Without tasks, the building has a low placeholder height.
- **FR-003**: A building's height MUST follow its number of tasks: the solid part is the completed tasks, an outline above it is the remaining tasks, and a faint line marks each task's floor. Up to 30 tasks each task is one floor; above 30 tasks the height stops at 30 floors and the label shows the true task count (feature 012 owns the rule).
- **FR-004**: Each building MUST show a progress bar that draws the construction progress number from the model. The map MUST NOT compute progress itself.
- **FR-005**: Each named agent (from its definition file) MUST have a labeled house. Watney MUST NOT have a house.
- **FR-006**: Watney's data core MUST be on the map from the start, in every project folder.
- **FR-007**: When the model places an agent inside a building, the map MUST show a roof cutaway placeholder on that building with the agent visible. Real cutaway and animation belong to later features.
- **FR-008**: Missing data MUST show as an empty colony (only the data core). Stale data MUST show as stale, with a mark that does not rely on color alone. Neither case MUST raise an error to the developer.
- **FR-009**: The game MUST open any folder with a `specs/` directory. For a folder without one, it MUST say so and change nothing.
- **FR-010**: A messages ticker MUST show one line per event, filled in from templates and the model's data, without a Claude session. A line written by Watney into the database MUST replace the template line for that event.
- **FR-011**: Each ticker line MUST name its source: the commander, Watney, or a named agent. A refused developer-only action MUST appear as Watney declining.
- **FR-012**: A sample sheet MUST draw every map-object kind the model defines, with sample data and a label for each, so the developer can compare it with the approved mockup. A test MUST fail when a kind has no drawing.
- **FR-013**: In this version all graphics MUST be shapes drawn by code. No asset files are used.
- **FR-014**: Scenes MUST be renderable to an image in tests, and the same colony JSON MUST give the same image, so golden-image comparison works.
- **FR-015**: The map MUST be read-only: nothing on it commits, merges, pushes, marks a spec Planned or changes the repo. Developer actions belong to feature 006.
- **FR-016**: State MUST NOT be shown by color alone; shape, texture or text also differs.

### Key Entities

- **Scene**: what is drawn for one colony state; a pure function of the colony JSON.
- **Map object**: one drawn thing, with a kind (feature building, house, data core, agent, progress bar, stale mark, cutaway), a label and a position.
- **Ticker line**: a source (commander, Watney or agent name), a time, and text from a template or from Watney.
- **Sample sheet**: one scene with every map-object kind drawn once.
- **Golden image**: the approved rendering a test compares with.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: For every use-case fixture, the rendered scene matches its approved golden image, and repeated rendering of the same colony gives identical images.
- **SC-002**: The developer can read each feature's progress (percent and floors done) from the map at a glance, without opening a file.
- **SC-003**: Opening a folder with a `specs/` directory but no data shows a map promptly with no error message.
- **SC-004**: The sample sheet shows 100 percent of the map-object kinds the model defines, checked by a test.
- **SC-005**: 100 percent of the acceptance scenarios here run as scenario-harness tests or golden-image checks, with no manual step except approving the sample sheet.
- **SC-006**: Every state that differs by color also differs by shape, texture or text.

## Assumptions

- DECIDED: the game writes ticker lines from templates; Watney's own lines are a report kind stored by feature 2.
- DECIDED: the UI technology is MonoGame with isometric 2D (see the open points).
- The final look is set by the style guide (feature 001's tree, not yet written). This spec uses the approved mockup (the whole-colony scene, concept with sample data) as the target for the sample sheet.
- Agent places other than houses and feature buildings (farm, alien site, trash area, research facility) are not drawn here. Their features add them.
- The model's map-object kind list (003) is the source for the sample sheet.
- Walking, welding and other animations belong to feature 005 and later; here agents are static.
- The real roof cutaway, the building stages (blueprint, hologram, annotated hologram, solid) and the Planned mark belong to feature 012; here a building is drawn with the solid and outline parts only.
- Developer-only actions (Mark Planned, approve a merge, and so on) are not on the map here; they come in feature 006.
- Watney's lines come from a Claude Code session using the game's tools (feature 007); until then templates are used.

### Open points

- DECIDED: MonoGame, isometric 2D. It is C# and can render a frame to PNG without a window for golden-image tests.
- DECIDED: a fixed floor height up to 30 tasks; above that the height stops at 30 floors and the label shows the true task count. Feature 12 owns the rule.
- DECIDED: for the first version a test command renders the sample sheet to PNG; a menu item in the game can come later.
