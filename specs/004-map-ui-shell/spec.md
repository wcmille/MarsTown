# Feature Specification: Map, UI Shell and Watney's Data Core

**Feature Number**: 004 (feature 4 of 14 in the vision)

**Created**: 2026-12-16

**Status**: Done (2026-12-16): built; accepted by the developer 2026-12-16; amendment (US7 to US11, FR-017 to FR-028, the layout move T081) built 2026-12-16; amendment (FR-015: the status sync at launch, T087, T088) built 2026-12-16; owed: the developer's walk in the window (T051, T067, T074) and acceptance (T069, T076), the candidates in tests/MarsTown.Game.Tests/Golden/candidates/ (*.firstrow.png, hover-*, size-*), T064 and T065 (notes to other style-guide pages and specs); amendment of 2026-12-18 (US12 to US14) built 2026-12-18: owed T107 (walk the rotation, buttons and drag), the T093 hand check, T091 reproduction in the running game, approval of the rotation-* and town-10-houses candidates; amendment 2026-12-18 (FR-028: building progress bars on hover only, T108-T111) built 2026-12-18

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

Each building shows how far construction has come. A progress bar shows the construction progress number the model provides. A building with tasks is taller than one without. The part for completed tasks is drawn solid and the part for remaining tasks is drawn as an outline above it, with a faint line for each task's floor. (Amended 2026-12-18: the bar is drawn only on hover, FR-028; at rest the floors show progress.)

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

1. **Given** a folder with a `specs/` directory containing no specs and no database, **When** the game opens it, **Then** the map shows only the data core (and the colony center, amended 2026-12-16, US10) and the ticker says the colony is empty; no error appears.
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

1. **Given** the model defines N map-object kinds, **When** the sample sheet is rendered, **Then** it shows all N, each with its kind name as a sheet caption (amended 2026-12-16: the drawings carry no label at rest; a second band shows each hovered with its label, FR-021).
2. **Given** a new kind is added to the model without a drawing, **When** the tests run, **Then** a test fails naming the kind.
3. **Given** the developer has approved the sheet and the approved image is stored as the golden image, **When** a drawing changes so that the sheet differs from it, **Then** the scene tests fail until the developer approves and stores a new image.

---

---

### User Story 7 - Pan the view with the middle mouse (Priority: P2) (amended 2026-12-16)

The developer presses the middle mouse button on the map and drags; the map follows the mouse. The view can never be moved so far that the board is no longer visible.

**Why this priority**: With many features the map is larger than the window; the arrow keys alone are slow.

**Independent Test**: Camera and session unit tests with a scene's board bounds; no graphics device.

**Acceptance Scenarios**:

1. **Given** the default view, **When** the developer presses the middle button at (600, 300) and drags to (650, 280), **Then** every map point is drawn 50 px right and 20 px up of where it was, and it stays so when the button is released.
2. **Given** a drag in progress, **When** the mouse moves further than the board allows, **Then** the view stops at the limit: at least 96 px of the board's bounding box stay inside the map area on each axis, and the map does not jump back when the mouse returns.
3. **Given** the view is already at its limit, **When** the developer presses an arrow key toward the edge, **Then** nothing moves.
4. **Given** the developer zooms out after panning to a limit, **When** the zoom makes the limit move, **Then** the view is brought back inside the limit.
5. **Given** the left or right button is dragged, **When** the mouse moves, **Then** the view does not move.

---

### User Story 8 - Zoom about the mouse (Priority: P2) (amended 2026-12-16)

The wheel zooms with the point of the map under the mouse staying where it is. If the mouse is not over the board, the view zooms about the center of the map area.

**Independent Test**: Camera unit tests: the world point under the mouse maps to the same screen point before and after.

**Acceptance Scenarios**:

1. **Given** the mouse over a building, **When** the wheel turns one step in, **Then** the building point under the mouse is drawn at the same screen point (within 1 px of rounding) and the scale grows by 0.1.
2. **Given** the mouse over the dark space outside the board or over the ticker strip, **When** the wheel turns, **Then** the zoom is about the center of the map area.
3. **Given** the scale is 2 (or 0.5), **When** the wheel turns further in (or out), **Then** nothing changes, the offset included.
4. **Given** a zoom out would leave the board less visible than the limit of US7, **When** it happens, **Then** the view is brought back inside the limit after the zoom.

---

### User Story 9 - Names appear only on hover (Priority: P1) (amended 2026-12-16)

At rest the map shows no name labels. When the mouse is over an object (building, house, data core, farm, agent figure, office, or any object a later feature adds), that object's label (white text on a dark box) is drawn, and only that one. The rule is in the style guide for every current and future object, and the sample sheet shows each kind at rest and hovered.

**Why this priority**: The labels hid the map; the developer asked for them on demand.

**Independent Test**: Scene tests: a scene built without a hover has no label primitive for any object kind; the same scene with a hover on an object has that object's label and no other.

**Acceptance Scenarios**:

1. **Given** any colony, **When** the scene is built with no hover, **Then** no primitive with a label part exists, for every map-object kind (a test per kind, and a test that fails when a kind draws its label at rest).
2. **Given** the mouse over a building, **When** the scene is drawn, **Then** that building's label appears above it with the full name and task count, and no other label appears.
3. **Given** the mouse over the farm, **When** the scene is drawn, **Then** the farm's white title appears; at rest it does not.
4. **Given** a figure standing in front of a building, **When** the mouse is on the figure, **Then** only the figure's label appears; on the building's wall away from the figure, only the building's.
5. **Given** the mouse over the label itself, **When** the scene is drawn, **Then** the label is not a target: only the object bodies under the mouse count.
6. **Given** an object with no name label (an alien, a plot) and a tooltip, **When** it is hovered, **Then** only its tooltip chip appears.
7. **Given** a building whose label is shortened at rest in earlier versions, **When** it is hovered, **Then** the label shows the full name.
8. **Given** the sample sheet, **When** it is rendered, **Then** every kind drawn here appears once at rest with no label and once hovered with its label.
9. **Given** a new map-object kind that draws its label at rest, **When** the tests run, **Then** a test fails naming the kind.
10. **Given** an object whose progress is 100 percent (the green bar), **When** the scene is drawn with no hover, **Then** no progress bar or percent is drawn for it; **When** the mouse is over it, **Then** its bar and percent appear with its label; an object at 99 percent or less keeps its bar at rest (FR-028). (Superseded 2026-12-18 by sc.10a.)
10a. **Given** a building at any progress, 0 to 100 percent, **When** the scene is drawn with no hover, **Then** no progress bar or percent is drawn for it; **When** the mouse is over it, **Then** its bar and percent appear with its label, and they go when the mouse leaves (FR-028, amended 2026-12-18).

---

### User Story 10 - See the colony center on the map (Priority: P2) (amended 2026-12-16)

The colony center is drawn on the map from the start, in every project folder, on the free tile below Watney's data core: tile (0, 2), 2 by 2 (D5, moved from (-2, 0) by the developer 2026-12-16; the developer said "The colony center can be next to Watney"). Picard, who is always at the colony center (005), stands inside it, with the roof cut away because someone is inside. This story holds whichever way the open desk questions go: it fixes the object, its tile and Picard's place only; beacons, the desk screen and where waiting items are shown are not part of it.

**Independent Test**: Scene tests for the object, tile and Picard's place; a golden candidate.

**Acceptance Scenarios**:

1. **Given** any colony, including an empty one, **When** the scene is built, **Then** a `colony-center` object stands at tile (0, 2), 2 by 2, and does not overlap the data core (0, 0), the audit office (4, 2), the review office (8, 2), the house row, the farm or any building.
2. **Given** Picard is at the colony center, **When** the scene is built, **Then** his figure is drawn inside it and its roof is cut away, as for any occupied building (FR-007).
3. **Given** the mouse over the colony center, **When** the scene is drawn, **Then** its label "Colony center · Picard" appears (US9).
4. **Given** the model's object list has no `colony-center` (an old colony JSON), **When** the scene is built, **Then** the center is still drawn (it exists from the start, 003 FR-006) and no error appears.
5. **Given** the sample sheet, **When** it is rendered, **Then** the colony center is drawn with the same drawing as the map (one drawing path), at rest and hovered.

---

### User Story 11 - Resize, maximize and full screen (Priority: P2) (amended 2026-12-16)

The developer can resize the window, maximize it, and toggle full screen (F11, suggestion), at any size or aspect ratio. The map uses the whole window: a bigger window shows more of the map at the same scale, a smaller one less; nothing is letterboxed or stretched. The ticker strip and the other screen-anchored parts stay anchored to their edges and fill the width. The default size, 1280 by 720, and so the golden images, do not change.

**Independent Test**: Scene and camera unit tests at several sizes; headless renders with `--size` for sizes other than the default.

**Acceptance Scenarios**:

1. **Given** the window is resized to 1920 by 1080, **When** the scene is drawn, **Then** the map area is the whole window above the ticker strip, the scale is unchanged, and the ticker strip fills the width at the bottom.
2. **Given** the window is made smaller than the map, **When** the scene is drawn, **Then** the pan limit (FR-018) is computed for the new map area and the board is still visible.
3. **Given** a resize while zoomed or panned, **When** the window changes size, **Then** the world point at the center of the map area stays at the center (the focus is kept).
4. **Given** a very wide (3440 by 1440) or a portrait (1080 by 1920) window, **When** the scene is drawn, **Then** no bar, stretch or overlap appears and the ticker strip lines do not run past the edge.
5. **Given** `--render ... --size 800x600`, **When** rendered, **Then** the PNG is 800 by 600; without `--size` it is 1280 by 720 and byte-identical to today's.
6. **Given** the developer presses F11, **When** the window is windowed, **Then** it goes full screen, and back to its previous size on the next press.

---

### User Story 12 - The building block outgrows the house row (Priority: P2) (amended 2026-12-18)

With more agents the house row gets longer, so each line of feature buildings along tx gets longer too.

**Independent Test**: layout tests on the column count, the building tiles and the first alien site.

**Acceptance Scenarios**:

1. **Given** up to 6 agent houses, **When** the map is laid out, **Then** a line holds 4 buildings, as today.
2. **Given** 7, 8 or 10 agent houses, **When** the map is laid out, **Then** a line holds 5, 6 or 7 buildings, and further buildings start new lines along ty.
3. **Given** any number of houses, **When** an alien site is drawn, **Then** the first site stands one tile past the last building column (tx 15 with 4 columns).

---

### User Story 13 - Turn the town (Priority: P2) (amended 2026-12-18)

Two buttons at the lower right of the map turn the town in steps of 45 degrees, so the developer can look at it from 8 sides.

**Independent Test**: scene, camera and session tests at all 8 views; golden candidates.

**Acceptance Scenarios**:

1. **Given** the game has started, **When** the map is drawn, **Then** the view is today's view.
2. **Given** any view, **When** the developer clicks rotate right, **Then** the town turns 45 degrees clockwise on screen; rotate left turns it 45 degrees counterclockwise; 8 clicks of one button return to the starting view.
3. **Given** a rotated view, **When** the mouse is over an object, **Then** that object (the topmost one drawn there) shows its label, upright, as in US9.
4. **Given** a rotated view with an occupied building, **When** drawn, **Then** the walls toward the viewer are cut away and the far walls and floor show the occupant.
5. **Given** a rotated view, **When** the developer pans or zooms, **Then** the limits of FR-018 and FR-019 hold for the rotated board, and the buttons and ticker have not moved.
6. **Given** a press and release on a button too short to span two frames, **When** handled, **Then** the town turns one step.

---

### User Story 14 - A drag starts at once (Priority: P1) (amended 2026-12-18)

The developer's bug: a middle-button drag pans only after a pause following the press.

**Acceptance Scenarios**:

1. **Given** the default view, **When** the developer presses the middle button and moves the mouse at once, **Then** the map follows from the point of the press.

---

### Edge Cases

- A spec name too long for its label: the label is shortened (amended 2026-12-16: the label is shown only on hover, with the full name, US9 sc.7).
- A feature with more than 30 tasks is drawn 30 floors high and its label shows the true task count (see FR-003).
- Two buildings or houses with the same label: both are shown and told apart (for example by number).
- An agent definition file that is malformed: the house is shown as unreadable and the ticker says so; the other houses are not affected.
- The model reports an object kind the map has no drawing for: a plain placeholder shape with its kind name is drawn, and a test fails.
- Color-blind developer: state is never shown by color alone.
- Pan, zoom and hover (amended 2026-12-16): the zoom limits 0.5 and 2 do not change the offset at the limit; a drag that ends outside the window or when the window loses focus ends the drag; the pan limit is checked after every pan, zoom and arrow key; with an empty colony the board is the data core's ground, so the limit still holds; the map area is the window above the ticker strip.
- Resize (amended 2026-12-16): a minimum window size (proposal 640 by 480); a window smaller than the minimum is held at the minimum; minimizing gives a zero-size window and is ignored; a ticker line wider than the window is shortened with an ellipsis (it never wraps); the banner and tooltip stay inside the window; high-DPI: sizes are in pixels of the back buffer, the scale does not change with DPI; the desk panel keeps its own layout (the desk is out of this story; open).
- Hover (amended 2026-12-16): overlapping objects give one label, the topmost; a label is never a hover target; an object with no label shows nothing new on hover (its tooltip chip, if it has detail); a figure standing in front of an object hides that object's label while the mouse is on the figure; no label during a middle-drag, over the ticker strip, outside the window, or while the colony center desk is open; moving the mouse from one object to another changes the label at once.
- The folder changes while the game is open: the map follows the model's next update; it never keeps its own copy of state.

## History

- 2026-12-18: Fixed: the rotate buttons moved with the camera; they now stay 16 px from the right edge and the ticker (FR-032, T112).
- 2026-12-18: Amended after the developer's words "I think I only want to show building health bars on mouseover" (built the same day; the developer approved the new renders): FR-028 now hides every progress bar and percent until hover, not only full ones; US9 sc.10a replaces sc.10. Tasks T108 to T111.
- 2026-12-18: US12 to US14 built (T089, T090, T092, T094 to T106). Buildings per line grow with the houses; 8 views with two rotate buttons and `--render --rotate`; mouse events are queued, so a drag starts at the press and a fast click registers (this also covers the menu button's fast click, 016 FR-034). The drag's cause was diagnosed from the code, not reproduced (T091), and event delivery in the real window is unproven (T093). Views 1 to 7 draw shapes, not sprites; the view is not remembered. Candidates: rotation-view-0 to 7, rotation-buttons, town-10-houses.
- 2026-12-18: Amended after the developer's decisions (documents only, not built): buildings per line grow with the number of agent houses (US12, FR-029, FR-030; the alien sites move with the last column); 8 view rotations with two on-map buttons (US13, FR-031 to FR-033); the middle drag that needs a pause is a bug (US14, FR-034); the roof number (012) is an exception to FR-020. Tasks T089 to T107.
- 2026-12-16: T087 and T088 built: `Program.Launch` runs `GameStatusSync` before the session first draws; `LaunchSyncTests` pin that `--render`, `FolderSource` and the refresh write nothing. No golden image changes.
- 2026-12-16: Amended after the developer's decision "Do the second one, run it in the game. New day and at launch." (every building showed STALE because nothing ran 003's status sync): FR-015 names the one write, the status sync at launch (003 FR-014). New tasks T087 and T088.
- 2026-12-16: Amendment built (T044 to T063, T068, T070 to T075, T081, T082, T084 to T086): middle-drag pan with the 96 px limit, zoom about the mouse, labels and full bars on hover only, the colony center at (0, 2) with Picard inside, offices at (4, 2) and (8, 2), the first building row at ty 8, resizable window with F11, `--hover` and `--size`. One candidate set in Golden/candidates/ (*.firstrow.png, hover-*, size-*); approved goldens unchanged, their tests skipped by name. Owed: the developer's walk and acceptance, T064, T065.

- 2026-12-16: Amended after the developer's words "anything at 100% shouldn't show its health bar (green) unless there is a mouse over": FR-028 and US9 sc.10; a full (green) progress bar and its percent are drawn only on hover, a bar below 100 percent stays at rest. Tasks T084 to T086; the images it changes are in the same `.hover.png` candidates (D6). The rule is in docs/style-guide/map.md.
- 2026-12-16: Amended after the developer's words: "I want to be able to pan with press and drag with the middle mouse. You cannot pan so far that you can no longer see the 'board' anywhere"; "I want zoom's focal point to be wherever the mouse is. It can be the center if the mouse isn't over the game board"; "I only want to show the white over black text when hovering over the object (agent, building, whatever). For the farm, this would be the white text. I also want this behavior for future things, and it'll need to be in the style guide". Added US7 to US11 (US11 after "I also would like to be able to maximize the screen so that it will fit any screen aspect ratio or size"; US10 after the developer's "The colony center can be next to Watney"), FR-017 to FR-027, SC-007, edge cases. FR-002 and FR-012 and SC-004 now read with labels on hover. The rule is in docs/style-guide/map.md; the board is docs/mockups/2026-12-16/Hover.dc.html. 004 stays Done; new tasks T044 to T080 (plan, tasks Phase 12). Nine or more approved golden images change when labels leave the rest state: new candidates only (plan, "Images that change"). Awaiting the developer: D1 to D4 (plan) and the board (T052).
- 2026-12-16: Planned.
- 2026-12-16: Feature 012 changes what FR-002 draws: a spec-only (blueprint) building is now flat, a no-task building with a plan is a hologram box (`floor_hologram`), and the placeholder cutaway is drawn only on a building with tasks. 012 T009 updated `Us1ColonyTests` sc.1 and `Us2ProgressTests` sc.2 to match. FR-013 still holds: no asset files are in the repo; 012's sprites are read only from a folder outside it (`--sprites`). The approved goldens are unchanged; their new renders wait in `Golden/candidates/` (012 T032).
- 2026-12-16: Watney's data core moved into the first spot of the house row and the houses one spot along (developer decision, docs/style-guide/map.md). Nine approved goldens change; the old images and tests are kept, the tests skipped by name, and the new renders wait in tests/MarsTown.Game.Tests/Golden/candidates/*.moved.png for approval.
- 2026-12-16: T043 built (developer decision): floors an agent reports before the merge are tentative (dashed outline, no fill, dashed floor lines; label done/total with the reported count in brackets). Approved goldens unchanged; new candidate tests/MarsTown.Game.Tests/Golden/candidates/tentative.png awaits approval.
- 2026-12-16: Built. T040 (window reads the model over 003's StoreReader and the ticker from the store's history, read-only; end-to-end scenarios), T041 (no assets, a test per scenario, not by color alone) and T042 (quickstart run) done. Owed: developer acceptance.
- 2026-12-16: the developer approved the seven golden images (three-specs, progress, cutaway, empty, stale, ticker, sample-sheet); they are in tests/MarsTown.Game.Tests/Golden/ and their tests run. T017, T021, T024, T027, T031 and T035 done.
- 2026-12-16: T039 done with the developer's decisions: no stale houses outside a git repository; a nameless agent file marks that agent's own house unreadable.
- 2026-12-16: T028-T038 built: ticker, ticker strip and --events, sample sheet and --render-sheet, camera, hover, window loop (marstown-game <folder>). T039 re-check against 003's output found two differences for decision.
- 2026-12-16: In progress. Headless render proof done (MonoGame DesktopGL hidden window, byte-stable PNGs). Scene library, renderer and the --render command built for US1 to US4 (T001-T016, T018-T020, T022-T023, T025-T026); five golden candidates in tests/MarsTown.Game.Tests/Golden/candidates/ await approval.
- 2026-12-16: two developer layout decisions, one change set (004 T081, T082): "The feature buildings should move +2 in the ty direction to allow more whitespace between those buildings and the Office Buildings" and "Colony center should be at 0,2 and the offices should move in the tx direction". In Watney coordinates: the first building row moves from ty 6 to ty 8 (`Layout.BuildingFirstY` 8; buildings at (3, 8) in rows of four at pitch 3); the first alien site, level with it, from (15, 6) to (15, 8); the colony center (2 by 2) from the proposed (-2, 0) to (0, 2); the audit office from (0, 2) to (4, 2) and the review office from (4, 2) to (8, 2) (the same 2-tile gap, +4 tx each); the farm (tx -6 to -3, top ty 4), the data core (0, 0) and the house row (ty 0) stay; the farm's depth becomes max(4, 3 x rows + 3). This spec owns the `Layout` constants: T081 is the one Red-Green task that changes them (`BuildingFirstY`, `AlienSiteFirstY`, `WorkplaceTile`, `ColonyCenterTile`) and T082 renders the candidates; specs 005, 006, 008, 009, 011, 012 and 014 each hold a task that waits for T081.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The game MUST show the colony as an isometric map, derived only from the headless colony model (003). The map keeps no private state.
- **FR-002**: Every feature (spec) MUST appear as a building with a label (the label is drawn only on hover, FR-020; amended 2026-12-16). Without tasks, the building has a low placeholder height.
- **FR-003**: A building's height MUST follow its number of tasks: the solid part is the completed tasks, an outline above it is the remaining tasks, and a faint line marks each task's floor. Up to 30 tasks each task is one floor; above 30 tasks the height stops at 30 floors and the label shows the true task count (feature 012 owns the rule).
- **FR-004**: Each building MUST show a progress bar that draws the construction progress number from the model. The map MUST NOT compute progress itself. The bar is drawn only on hover (FR-028, amended 2026-12-18).
- **FR-005**: Each named agent (from its definition file) MUST have a labeled house. Watney MUST NOT have a house.
- **FR-006**: Watney's data core MUST be on the map from the start, in every project folder.
- **FR-007**: When the model places an agent inside a building, the map MUST show a roof cutaway placeholder on that building with the agent visible. Real cutaway and animation belong to later features.
- **FR-008**: Missing data MUST show as an empty colony (only the data core). Stale data MUST show as stale, with a mark that does not rely on color alone. Neither case MUST raise an error to the developer.
- **FR-009**: The game MUST open any folder with a `specs/` directory. For a folder without one, it MUST say so and change nothing.
- **FR-010**: A messages ticker MUST show one line per event, filled in from templates and the model's data, without a Claude session. A line written by Watney into the database MUST replace the template line for that event.
- **FR-011**: Each ticker line MUST name its source: the commander, Watney, or a named agent. A refused developer-only action MUST appear as Watney declining.
- **FR-012**: A sample sheet MUST draw every map-object kind the model defines, with sample data, once at rest (no label) and once hovered (label shown; amended 2026-12-16), so the developer can compare it with the approved mockup. A test MUST fail when a kind has no drawing.
- **FR-013**: In this version all graphics MUST be shapes drawn by code. No asset files are used. (2026-12-18: except the window and taskbar icon, `Icon.bmp` and `Icon.ico`, which the developer's build added.)
- **FR-014**: Scenes MUST be renderable to an image in tests, and the same colony JSON MUST give the same image, so golden-image comparison works.
- **FR-015**: The map MUST be read-only: nothing on it commits, merges, pushes, marks a spec Planned or changes the repo. Developer actions belong to feature 006. One exception (003 FR-014, amended 2026-12-16): when `marstown-game <folder>` opens a folder it runs 003's status sync once, before the first draw, which writes the status copies through the store port as `marstown sync-status` does; with no repository, no store, an unreadable store or a failed sync it does nothing and shows no error. The render commands and the 2-second refresh never write.
- **FR-016**: State MUST NOT be shown by color alone; shape, texture or text also differs.
- **FR-017** (amended 2026-12-16): Pressing the middle mouse button and dragging MUST pan the view so the map point under the mouse stays under it; the arrow keys keep panning.
- **FR-018** (amended 2026-12-16): The view MUST NOT be panned, zoomed or moved by keys so far that fewer than 96 px (guess, D4) of the board's bounding box remain inside the map area on either axis.
- **FR-019** (amended 2026-12-16): The wheel MUST zoom about the mouse position when it is over the board, else about the center of the map area; scale stays between 0.5 and 2.
- **FR-020** (amended 2026-12-16): A name label (white text on a dark box) MUST be drawn only while the mouse is over its object, for every map-object kind, today's and later ones; at most one label at a time (the topmost object); a label is never a hover target. State text (progress bar, percent, STALE, the alien count, state tags, ticker, banner) is not a label and stays visible (D2). Amended 2026-12-18: two exceptions. The feature number stenciled on a building roof (012 FR-024) is part of the drawing, not a label, and shows at rest. All white farm text, including "not measured", shows only on hover (008 FR-024, built with 008).
- **FR-021** (amended 2026-12-16): The hover rule MUST be written in the style guide (docs/style-guide/map.md) and the sample sheet MUST show how a label appears on hover.
- **FR-022** (amended 2026-12-16): A test MUST fail when a map-object kind draws its label without hover.
- **FR-025** (amended 2026-12-16): The window MUST be resizable and maximizable at any size and aspect ratio above a minimum (proposal 640 by 480), with F11 toggling full screen (proposal); the map area MUST be the whole window above the ticker strip, at the unchanged scale, never letterboxed or stretched.
- **FR-026** (amended 2026-12-16): Screen-anchored parts (the ticker strip, the banner, the tooltip) MUST stay anchored to their edges and fit the width; the camera keeps the world point at the center of the map area across a resize; pan limit, zoom about the mouse and hover MUST use the current size.
- **FR-027** (amended 2026-12-16): The default render size MUST stay 1280 by 720 and the approved golden images MUST NOT change; `--render` takes an optional `--size WxH` for other sizes.
- **FR-028** (amended 2026-12-16, developer: "anything at 100% shouldn't show its health bar (green) unless there is a mouse over"): a progress bar at 100 percent (the green full bar) and its percent text MUST be drawn only while the mouse is over its object, like the label (FR-020), for every object kind with a progress bar, today's and later ones; a bar below 100 percent stays visible at rest. This narrows D2 for full bars only. **Superseded 2026-12-18** (developer: "I think I only want to show building health bars on mouseover"): a progress bar and its percent text MUST be drawn only while the mouse is over its object, at every progress value, for every object kind with a progress bar. At rest, progress is shown by the solid and outline floors (FR-005 of 012). STALE marks and other state text stay visible at rest.
- **FR-023** (amended 2026-12-16, proposal D1): The label is the object's name above it; the tooltip chip near the mouse stays only for detail beyond the name and never repeats the label.
- **FR-024** (amended 2026-12-16, proposal D5): The colony center MUST be drawn on the map from the start, at tile (0, 2), 2 by 2, in Watney coordinates (moved from (-2, 0) 2026-12-16), with Picard inside and its roof cut away. Beacons on the map and the desk screen are not part of this requirement (undecided).
- **FR-029** (amended 2026-12-18): Feature buildings MUST be laid in lines along tx, further lines following along ty as before. The number of buildings per line, N, MUST be the smallest number, never under 4, whose last building reaches past (greater tx than) the far edge of the last agent house: with H houses, the lot's far edge 3N + 2 is greater than 2H + 1. N is 4 for up to 6 houses, 5 for 7, 6 for 8, 7 for 10. This supersedes "rows of four" wherever it is written.
- **FR-030** (amended 2026-12-18): The alien sites (009) MUST stand just past the last building column with today's gap: the first site's tx is 3N + 3 (15 with N = 4); ty and pitch are unchanged. No two map objects may overlap at any house or building count.
- **FR-031** (amended 2026-12-18): The map MUST have 8 views, 45 degrees apart. The default is today's view, drawn exactly as today. Rotate right MUST turn the town clockwise on screen and rotate left counterclockwise. The projection, the draw order, hit testing and hover, the cutaway walls (the walls toward the viewer are the ones removed), the pan limit and zoom MUST all follow the view. Figures, text, labels, bars, tags and bubbles MUST stay upright, and screen-anchored parts MUST NOT turn. The roof number (012 FR-024) is fixed to its roof and turns with it.
- **FR-032** (amended 2026-12-18): Two buttons, rotate left and rotate right, MUST be drawn on the map at its lower right, above the ticker strip, anchored there at any window size, in the style of the menu button (016 FR-001, FR-003), and told apart by shape, not color. One click is one step. While the pointer is on a button the map under it is not a target; while a modal dialog or the desk is open the buttons do nothing. (Amended 2026-12-18, developer report: they are screen parts that pan, zoom and resize never move, 16 px from the window's right edge and 16 px above the ticker strip; the drawing had moved with the map while clicks did not.)
- **FR-033** (amended 2026-12-18): A click on an on-map button MUST register however fast it is, including a press and release between two frames.
- **FR-034** (amended 2026-12-18, bug): A middle-button drag MUST pan from the point of the press even when the mouse moves immediately after it (FR-017).

### Key Entities

- **Scene**: what is drawn for one colony state; a pure function of the colony JSON.
- **Map object**: one drawn thing, with a kind (feature building, house, data core, agent, progress bar, stale mark, cutaway), a label and a position.
- **Ticker line**: a source (commander, Watney or agent name), a time, and text from a template or from Watney.
- **Camera** (amended): offset and scale of the view, with the board bounds it must keep visible.
- **Hover target** (amended): the object under the mouse, whose label is drawn.
- **Sample sheet**: one scene with every map-object kind drawn once.
- **Golden image**: the approved rendering a test compares with.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: For every use-case fixture, the rendered scene matches its approved golden image, and repeated rendering of the same colony gives identical images.
- **SC-002**: The developer can read each feature's progress (percent and floors done) from the map at a glance, without opening a file. (Amended 2026-12-18: floors done at a glance; the percent on hover.)
- **SC-003**: Opening a folder with a `specs/` directory but no data shows a map promptly with no error message.
- **SC-004**: The sample sheet shows 100 percent of the map-object kinds the model defines, each at rest and hovered (amended 2026-12-16), checked by a test.
- **SC-005**: 100 percent of the acceptance scenarios here run as scenario-harness tests or golden-image checks, with no manual step except approving the sample sheet.
- **SC-006**: Every state that differs by color also differs by shape, texture or text.
- **SC-007** (amended 2026-12-16): No scene built without a hover contains a label, for every kind (test); a zoom about a point leaves that point within 1 px; no pan or zoom leaves less of the board visible than the limit (tests).
- **SC-008** (amended 2026-12-18): At each of the 8 views, hover names the object drawn under the mouse, the board stays within the pan limit, and view 0 gives the same primitives as before the amendment; for 0 to 20 houses no two objects overlap (tests).

## Assumptions

- DECIDED: the game writes ticker lines from templates; Watney's own lines are a report kind stored by feature 2.
- DECIDED: the UI technology is MonoGame with isometric 2D (see the open points).
- The final look is set by the style guide (feature 001's tree, not yet written). This spec uses the approved mockup (the whole-colony scene, concept with sample data) as the target for the sample sheet.
- Agent places other than houses, feature buildings and the colony center (the center from the 2026-12-16 amendment; farm, alien site, trash area, research facility) are not drawn here. Their features add them.
- The model's map-object kind list (003) is the source for the sample sheet.
- Walking, welding and other animations belong to feature 005 and later; here agents are static.
- The real roof cutaway, the building stages (blueprint, hologram, annotated hologram, solid) and the Planned mark belong to feature 012; here a building is drawn with the solid and outline parts only.
- Developer-only actions (Mark Planned, approve a merge, and so on) are not on the map here; they come in feature 006.
- Watney's lines come from a Claude Code session using the game's tools (feature 007); until then templates are used.

### Open points

- DECIDED: MonoGame, isometric 2D. It is C# and can render a frame to PNG without a window for golden-image tests.
- DECIDED: a fixed floor height up to 30 tasks; above that the height stops at 30 floors and the label shows the true task count. Feature 12 owns the rule.
- DECIDED: for the first version a test command renders the sample sheet to PNG; a menu item in the game can come later.
