# Feature Specification: Farm and Sols

**Feature Branch**: `n/a (spec directory 008-farm-and-sols; no branch is created for a draft)`

**Created**: 2026-12-16

**Status**: In progress (2026-12-21); built T001-T030, T032-T055; owed: T031 (a Start new day button and run-in-progress indicator on the desk, which need an approved mockup), T056 (the developer hovers the plots in the window and accepts), the developer's look at 7 golden candidates (farm, farm-five-buildings, farm-nine-buildings, farm-deep-wrights-five, farm-deep-empty, farm-deep-stale, hover-farm)

**History**: 2026-12-16 Planned. 2026-12-16 T001-T015 built, paused by the developer before T017. 2026-12-16 resumed; T016-T036 built on hodor/008-farm-and-sols up to the items owed above; decisions recorded: the permission port takes the actor as a string, the folders are `Plots/` and `Days/`, small files are grouped only when there are two or more. 2026-12-16 the farm moved up and left of the buildings (developer layout decision, docs/style-guide/map.md "Growth directions"); its golden candidate was re-rendered and awaits approval again. 2026-12-16 009 built T037's adapters (`LostAlienCloserAdapter`, `TrackedTestsAdapter`, Farm now references MarsTown.Aliens) and changed the test-run record to every red result plus tracked greens (009 T018-T019, research R13). 2026-12-16 amended (US5, the farm's ty extent follows the building rows): developer request "The farm should extend as far in the ty direction as the feature buildings."; decisions D1 to D5 recorded below the edge cases (plan.md and research.md R14); mockup waived by the developer ("No need to approve images on that one. Just do it."), so the drawing tasks T038 to T046 carry no mockup gate; golden images still follow the golden policy (new candidates only, each approved individually later); new tasks T038 to T047 owed. 2026-12-16 developer decision "The feature buildings should move +2 in the ty direction to allow more whitespace between those buildings and the Office Buildings": the first building row moves from ty 6 to ty 8 (004 T081, the one constant change), so the depth rule is unchanged in form (it is written from `Layout.BuildingFirstY`) but its numbers become 3 x rows + 3 (6, 9, 12, 15 for 1 to 4 rows); owed here: T048. The same day the offices moved to (4, 2) and (8, 2) and the colony center to (0, 2) (004 T081); the farm (tx -6 to -3) stays clear of all of them. 2026-12-16 developer decision "Do the second one, run it in the game. New day and at launch." (003 FR-014 amended): T031's Start new day run also runs 003's status sync once after the gate allows the day; T031 text and the plan updated; T031 stays owed (its button needs an approved mockup). 2026-12-16 T038-T047 built: `Layout.FarmDepth` (derived from the first building row's ty, pitch and size), `FarmNow.AreaFor`, `FarmFigureTile(k, depth)`, a rectangular farm footprint, the stale shade and the empty fallow slab; five golden candidates await approval. 2026-12-18 amended after the developer's decisions (documents only, not built): the farm widens toward -tx with the buildings, and all white farm text shows only on hover, for the plot under the pointer (FR-022 to FR-025, SC-007, tasks T049 to T056). 2026-12-21 T016 and T048 recorded as done: their candidates (farm, farm.firstrow and the five US5 images) were promoted to Golden/ on 2026-12-16 under the developer's optimistic image policy (commit 891c92c). T049-T055 built: the farm widens with the building line (`Layout.FarmWidthFor`, `FarmTileFor`, `FarmFigureTile(k, depth, perRow)`, `SceneBuilder.FarmTiles`, which the folder's treemap area now uses; it used 4 buildings per line before), each plot is a hover target of its own (`farm-plot:<path>`) whose text shows only on hover through `Shapes.Label`, the stale hatch is no longer a hover target so plots stay hoverable on a stale farm, and a not-measured plot is hatched; 7 golden candidates rendered, their tests skipped by name. Decision taken here (open in plan.md): a not-measured plot's two texts show as one label, "Name · not measured"; the farm title shows only where no plot is under the pointer (an empty farm).

**Input**: User description: "Feature 8, farm and sols: Start new day runs CodeMetrics, the farm is a gamified treemap (size = cyclomatic complexity, picture = code coverage), daily snapshots, stale handling."

## User Scenarios & Testing *(mandatory)*

Every scenario below is written to become a scenario-harness test (a small fixture repo, a script of events, the expected colony as JSON) or a golden-image check of the rendered farm. CodeMetrics is read through a small reader that tests fake, so no scenario runs the real tool.

### User Story 1 - The farm shows code health (Priority: P1)

The developer looks at the farm and sees greenhouses, one per piece of code, forming a treemap of the CodeMetrics report. A bigger plot means more complex code. A healthy, well-covered plot is green and thriving; a poorly covered one is red and weedy or has cracked glass.

**Why this priority**: The farm is the visible payoff of the feature and works from a single report, before any daily cycle exists.

**Independent Test**: Give the fake reader a fixed report and check the derived farm plots and, separately, a golden image of the farm.

**Acceptance Scenarios**:

1. **Given** a fake report with files A (complexity 40) and B (complexity 10), **When** the farm is derived, **Then** A's plot is larger than B's, in the ratio of their complexity.
2. **Given** the coverage states in FR-017 and files A (high line coverage), B (low) and C (in between), **When** the farm is derived, **Then** A is marked healthy, B is marked broken and C is marked struggling.
3. **Given** the rendered farm, **When** a plot is healthy it shows crops in green, and when broken it shows weeds and cracked glass in red, so that the two differ by shape or texture, not by color alone.
4. **Given** a file with no coverage measurement, **When** the farm is derived, **Then** its plot is shown as not measured, never as broken.

---

### User Story 2 - Start a new day (Priority: P1)

The developer presses Start new day. The game runs CodeMetrics, re-reads its report, runs the project's fast tests itself (the game's own test run), stores a dated snapshot of the derived colony, and advances the sol counter. Only the developer can do this. Features 7 and 9 depend on this feature for the game's own test run.

**Why this priority**: Sols are the game's clock and the source of every later snapshot (including the time-lapse in feature 13).

**Independent Test**: Script a Start new day as the commander with a fake reader and a fake test runner that succeed; check the sol counter, the stored snapshot and the recorded test results.

**Acceptance Scenarios**:

1. **Given** sol 3 and a fake reader that returns a new report, **When** the commander starts a new day, **Then** CodeMetrics is run once, the farm reflects the new report, a dated snapshot of the colony for sol 4 is stored, and the counter reads sol 4.
2. **Given** no snapshot has ever been stored, **When** the commander starts a new day for the first time, **Then** snapshot 1 is stored and the counter reads sol 1.
3. **Given** sol 3, a fake reader that succeeds and a fake test runner that reports test T1 failing and T2 passing, **When** the commander starts a new day, **Then** the project's fast tests are run once, the results for T1 and T2 are recorded as of that day for features 7 and 9 to use, and the game's result wins over any earlier agent report that disagrees.
4. **Given** sol 3, a fake reader that succeeds and a fake test runner that cannot run, **When** the commander starts a new day, **Then** the test results are recorded as unreadable (shown as stale, never as passing), the day still advances to sol 4, and a message says the test run failed.
5. **Given** a snapshot exists for sol 4, **When** the snapshot is read, **Then** it contains the derived colony as JSON for that sol and its date.
6. **Given** Watney or a named agent attempts Start new day, **When** the permission table is checked, **Then** it is refused, no CodeMetrics run and no test run starts, and the counter is unchanged.

---

### User Story 3 - A failed run leaves a stale farm (Priority: P1)

If CodeMetrics fails, the game keeps the old report, marks the farm stale and does not advance the day. A missing or stale report shows an empty or stale farm, never an error.

**Why this priority**: The game must keep working when its metrics tool is broken, absent or slow.

**Independent Test**: Script Start new day with a fake reader that fails, then with a reader that has no report at all.

**Acceptance Scenarios**:

1. **Given** sol 3 and a fake reader that fails, **When** the commander starts a new day, **Then** the old report is kept, the farm is marked stale, the sol counter still reads 3, no new snapshot is stored, and a message says the run failed.
2. **Given** no report has ever existed, **When** the farm is shown, **Then** it is empty and labeled as having no data, with no error. (Amended 2026-12-18: the "no data" text shows on hover, FR-024.)
3. **Given** a report older than the staleness limit, **When** the farm is shown, **Then** it is marked stale and still shows the old plots.
4. **Given** a stale farm and a later successful run, **When** the commander starts a new day, **Then** the stale mark clears and the day advances by one.

---

### User Story 4 - Snapshots build a history (Priority: P2)

Each new day adds a dated snapshot, so later features can replay the colony. Snapshots are plain JSON files at a fixed path in the repo. Picard commits them; the game never commits. The sol counter follows the main checkout's copy of the snapshots.

**Why this priority**: It feeds time-lapse (feature 13) but is not needed to see the farm today.

**Independent Test**: Script three days and check three snapshots with consecutive sol numbers.

**Acceptance Scenarios**:

1. **Given** three successful new days, **When** snapshots are listed, **Then** there are three, in sol order, each with its date.
2. **Given** one failed day between two successful ones, **When** snapshots are listed, **Then** the failed day left no snapshot and the sol numbers stay consecutive.
3. **Given** a snapshot is stored, **When** the repo is checked, **Then** the file is at the fixed snapshot path, uncommitted, and the game has made no commit, merge or push.
4. **Given** the main checkout holds snapshots for sols 1 to 5 and a worktree's copy holds sols 1 to 3, **When** the sol counter is read in the worktree, **Then** it follows the main checkout and reads sol 5.

---

### User Story 5 - The farm is as deep as the buildings (Priority: P2)

Added 2026-12-16 from the developer's request: "The farm should extend as far in the ty direction as the feature buildings." The buildings stand in rows of four that grow toward larger ty as features are added. The farm keeps its width (4 tiles of tx; SUPERSEDED 2026-12-18, FR-022) and its top tile, and its depth along ty follows the buildings: its near (largest-ty) edge reaches the same ty as the far edge of the last building row. With one row of buildings it is the 4 by 4 farm of today; each further row makes it 3 tiles deeper. The treemap packs the same plots into the taller area, and Wright's figures use the extra tiles.

**Why this priority**: it is a layout refinement; the farm already works at 4 by 4.

**Independent Test**: Layout tests on the farm's height for 0, 1, 4, 5 and 9 buildings, a treemap test on a 4 by H area, and a scene test that the farm never overlaps another object; a golden candidate for a colony with more than one building row.

**Acceptance Scenarios**:

1. **Given** 1, 4, 5 and 9 feature buildings, **When** the farm's footprint is computed, **Then** its height in tiles along ty is 6, 6, 9 and 12 (`BuildingFirstY` + `BuildingPitch` x (rows - 1) + `BuildingSize` - 4, which is 3 x rows + 3 with the first row at ty 8; it was 4, 4, 7 and 10 while the first row was at ty 6), its width stays 4 and its top tile stays (-6, 4). (Width 4 and tile (-6, 4) SUPERSEDED 2026-12-18 for more than 4 buildings per line, FR-022.)
2. **Given** any building count, **When** the farm's near edge is compared with the buildings, **Then** the farm's ty extent equals the far edge of the last building row (ty `BuildingFirstY` + `BuildingPitch` x (rows - 1) + `BuildingSize`, which is 3 x rows + 7 at ty 8), and is never less than today's 4 by 4 (0 buildings gives 4 by 4).
3. **Given** any building count from 0 to 40, **When** the map is laid out, **Then** the farm overlaps no building, house, office (0, 2) and (4, 2), the colony center (0, 2), the data core, an alien site or any other object.
4. **Given** a fixed report and a farm 4 tiles wide and H tiles deep, **When** the farm is derived, **Then** the plots are laid out by the squarified treemap in an area with the same shape (4 : H), each plot's area stays proportional to its complexity, and the same report gives the same layout. (Amended 2026-12-18: the shape is width : H, FR-022.)
5. **Given** k Wright figures at the farm, **When** the farm grows from 4 to H tiles deep, **Then** the k-th figure stays on the same tile for every k below 16, and the order wraps only after 4 x H tiles. (Amended 2026-12-18: the wrap is after width x H tiles, FR-023.)
6. **Given** a stale or empty farm taller than 4 tiles, **When** it is drawn, **Then** the stale and no-data labels stay at the top of the farm and the whole footprint shows the state. (Amended 2026-12-18: the STALE mark stays at the top; the "no data" text is hover-only, FR-024.)

---

### Edge Cases

- The report contains a file that no longer exists in the repo: its plot is dropped or marked gone DECIDED: the plot is dropped and the file is listed in the snapshot.
- Cyclomatic complexity of zero or a missing value: the plot is labeled.
- A very large report: the treemap still fits the farm area.
- CodeMetrics takes a long time: the day does not advance until it ends; the game stays usable and shows that a run is in progress.
- Start new day pressed twice quickly: the second press is ignored while a run is in progress.
- Snapshot write fails: the day does not advance.
- No feature buildings: the farm is the 4 by 4 minimum, as before. One row of one to four buildings: 4 by 6 (the first row starts at ty 8, so its far edge is at ty 10; 2026-12-16, before the +2 move the farm stayed 4 by 4 for one row).
- A building count that is not a multiple of four: the last row counts in full (5 buildings are 2 rows), because the row's far edge is where the buildings end.
- Many rows: the farm keeps growing with the buildings; the map pans (004), nothing else stands below the farm, and the report's plots stay at most the 40 riskiest files plus the not-measured list (research R1), so the plots just get larger.
- The farm gets deeper when a new row of buildings begins: the treemap is re-laid out in the new area, so plots move once per row, never otherwise (same report, same count, same layout).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The farm MUST show one greenhouse (plot) per unit in the CodeMetrics report, laid out as a treemap.
- **FR-002**: A plot's size MUST be the cyclomatic complexity of what it stands for.
- **FR-003**: A plot's picture MUST be chosen by code coverage: green and thriving for healthy, red for broken or weedy.
- **FR-004**: Plot states MUST also differ by shape or texture (crops versus weeds, cracked glass), never by color alone.
- **FR-005**: A plot with no coverage measurement MUST be shown as not measured, never as broken.
- **FR-006**: "Start new day" MUST be available only to the commander. Refusals for any other actor MUST follow the shared permission table.
- **FR-007**: Start new day MUST run CodeMetrics, re-read its report, run the project's fast tests (the game's own test run) and record their results, store a dated JSON snapshot of the derived colony, and advance the sol counter by one, in that order. The first Start new day makes snapshot 1.
- **FR-016**: The game's own test run at Start new day MUST be owned by this feature, through a small test-runner interface that tests can fake. Its results MUST be recorded per test (red or green) as of that day; when it disagrees with an agent's report, the game's run wins. If the test run cannot be read, the results MUST be recorded as unreadable and shown as stale, and the day MUST still advance. Features 7 and 9 depend on this; until it is built they work from agent reports only.
- **FR-008**: If CodeMetrics fails, the game MUST keep the old report, mark the farm stale, not advance the day, store no snapshot, and say so in the messages.
- **FR-009**: A missing or stale report MUST show an empty or stale farm, never an error.
- **FR-010**: CodeMetrics MUST be read through a small reader interface that tests can fake; no test depends on the real tool.
- **FR-011**: The game MUST run CodeMetrics as a separate program in its own repository (`..\CodeMetrics`) and MUST NOT include its code.
- **FR-012**: Snapshots MUST be stored as dated JSON files at a fixed path in the repo, so the time-lapse feature can replay them. Picard commits the files; the game MUST NOT commit, merge or push.
- **FR-013**: The sol counter MUST be derived from stored data, not kept as private game state: it is the highest sol number among the snapshots in the main checkout's copy, whichever worktree the game runs in.
- **FR-014**: The farm MUST be the place for Wright's code quality work (the farm is Wright's workplace type); this feature shows the farm, not Wright's presence, which is feature 5's concern.
- **FR-015**: Where the CodeMetrics report gives coverage per file is DECIDED: files with no coverage figure show as a gray fallow plot marked "not measured", never red. Asking CodeMetrics to report coverage for every file is a separate change for the developer to decide.
- **FR-017**: Line coverage MUST map to three states: low (broken), in between (struggling) and high (healthy). The threshold values are plan constants, not set in this spec; changing them changes only the scenarios and the constants they use.

- **FR-018**: The farm's width MUST stay 4 tiles of tx and its top tile MUST stay (-6, 4). Its depth in tiles along ty MUST be `max(4, BuildingFirstY + BuildingPitch x (rows - 1) + BuildingSize - 4)` (4 is the farm's top ty), which is `max(4, 3 x rows + 3)` with the first row at ty 8 (it was 3 x rows + 1 at ty 6), where rows is the number of building rows drawn (ceil of the building count over 4; `Layout.BuildingsPerRow`, `BuildingPitch`, `BuildingSize`, `BuildingFirstY`), so its near edge is at the ty where the last row of buildings ends. (Width, top tile and "over 4" SUPERSEDED 2026-12-18 by FR-022 and 004 FR-029: rows = ceil(buildings / N).)
- **FR-019**: The farm MUST NOT overlap any other map object at any building count (buildings, houses, offices, colony center, data core, alien sites). It has no cap on its depth (decision D1).
- **FR-020**: The treemap MUST be laid out in an area of the farm's shape (4 : depth), deterministically, with plot area proportional to complexity (FR-002); a farm taller than 4 deep makes plots larger, never more numerous. (Shape amended 2026-12-18: width : depth, FR-022.)
- **FR-021**: Wright's figure tiles (`Layout.FarmFigureTile(k)`) MUST use the farm's own tiles in the same order, ty ascending then tx descending from (-3, 4), wrapping after width x depth tiles, so a figure's tile does not change when the farm grows (for k below 16), and the figure drawing still leaves the farm's marks unchanged (014 research R13). (Amended 2026-12-18 by FR-023.)
- **FR-022** (amended 2026-12-18): The farm MUST widen toward -tx by as many tiles as the building lines gain along tx over today's 4 buildings (004 FR-029): width = 4 + 3 x (N - 4). Its near edge (tx -2) is fixed, so its top tile is (-2 - width, 4). Depth follows FR-018. The treemap area has the shape width : depth.
- **FR-023** (amended 2026-12-18): Wright's figures use the 4 near columns first, in today's order (the k-th tile is unchanged for k below 16), then the added columns, wrapping after width x depth tiles.
- **FR-024** (amended 2026-12-18): All white farm text (plot names, "not measured", "no data") MUST be hidden until hover. Hovering shows the text of the plot under the pointer only, as white on black, drawn by the same code and in the same style as the other hover labels (004 FR-020). The STALE mark, a state mark shared with other objects, stays.
- **FR-025** (amended 2026-12-18): With its text hidden, a not-measured plot MUST still differ from every other plot state by shape or texture, not color alone (FR-004, FR-005).

### Key Entities

- **Report**: the CodeMetrics output as read by the reader: per-file complexity, coverage where measured, size, the commit and date of the run, and a staleness flag.
- **Plot**: a farm greenhouse for a file or group of files: size, health state, and a not-measured state.
- **Sol**: one game day, with a number and a date.
- **Snapshot**: the derived colony stored for a sol, as dated JSON at a fixed path in the repo.
- **Test result**: the red, green or unreadable outcome for a named test, from the game's own test run at Start new day.
- **Farm state**: fresh, stale, or empty.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: For any fixed fake report, the plot sizes are proportional to the reported complexity, and the same report always gives the same farm.
- **SC-002**: Each successful Start new day adds exactly one snapshot and advances the sol counter by exactly one; each failed CodeMetrics run adds none and advances none. The first successful day makes snapshot 1.
- **SC-003**: With a failing or absent CodeMetrics, the game shows a farm (stale or empty) and no error screen in 100% of scripted cases.
- **SC-004**: A viewer can tell a healthy plot from a broken one in a grayscale golden image.
- **SC-006**: For 0, 1, 4, 5, 9, 13 and 17 buildings the farm is 4, 6, 6, 9, 12, 15 and 18 tiles deep (first row at ty 8; computed from `Layout.BuildingFirstY` in the tests, with one literal check), equal to the buildings' ty extent and never under 4, and in every case it overlaps no other object. (These depths are for 4 buildings per line; amended 2026-12-18, 004 FR-029.)
- **SC-007** (amended 2026-12-18): With no hover the farm has no white text; with the mouse on a plot only that plot's text is shown; a not-measured plot differs from the others in a grayscale image; width is 4, 7 and 13 for N = 4, 5 and 7 (tests).
- **SC-005**: 100% of Start new day attempts by Watney or a named agent are refused with no effect.

## Decisions (US5, recorded 2026-12-16; the developer said "Just do it", so these are decided with Picard's recommendation)

| ID | Decision |
|---|---|
| D1 | No cap on the farm's depth: it follows the buildings (which are not capped). Nothing stands below it, the map pans, and the plot count is already limited by the report. Revisit only if a real colony makes the map unusable. |
| D2 | Depth counts building rows, not buildings: the last row counts in full even if it holds one building. The farm changes depth only when a row begins (every 4 features). |
| D3 | The treemap is laid out in the 4 : depth area, so plots stay about square on the ground; the plots re-pack when the depth changes (once per row). Alternative rejected: keeping the old 4 by 4 treemap and stacking empty ground under it, which would leave most of the farm blank. |
| D4 | Wright's figure order is unchanged and starts at the same tile, so figures stay put as the farm grows; it wraps after 4 x depth tiles. |
| D5 | The farm title appears on hover at the top of the farm, and the STALE and no-data marks stay at the top, where they are today; a stale farm shades all of its footprint; an empty farm is one gray fallow slab over the whole footprint labeled "no data". |

D3 to D5, amended 2026-12-18: the area is width : depth (FR-022), figures follow FR-023, and the farm title and "no data" text are hover-only (FR-024).

## Assumptions

- DECIDED: sol numbering starts at 1.
- CodeMetrics is a separate Python program in its own repository, `..\CodeMetrics`. It writes Markdown reports; the game reads the Markdown, never its HTML output.
- The report gives, per file, size, complexity, branch coverage, line coverage and fast-test coverage, and lists files with no measurement as "not measured" with a reason. Whether CodeMetrics reports coverage for all files is a separate change for the developer (see FR-015); until then files without a figure are shown as not measured.
- The first version relies on the report's own staleness flag and on file age to decide when the farm is stale; the exact limit is chosen in planning.
- Places for Scrooge, Xavier and Wright's other work are out of scope (feature 14).
- The "tall buildings" scaling point is out of scope here; it belongs to feature 12.
- Time-lapse replay is out of scope (feature 13); only the snapshots are stored here.
- MVP graphics are shapes drawn by code, with no asset files.

## Dependencies

- **Feature 2, Colony store**: the shared database that holds snapshots, sol events and the stale marker.
- **Feature 3, Colony model**: the headless model that derives the farm, the place registry (the farm place), actors and permissions, and the scenario harness.
- **Feature 4, Map, UI shell and Watney's data core**: the map, the messages ticker, and the stale and missing data display.
- **Feature 6, Colony center desk**: the Start new day action lives in the colony center as a developer-only action.
- **Features 7 and 9** depend on this feature (the game's own test run); this feature does not depend on them.
- **Feature 5, Agent presence** (soft): Wright appears at the farm; the farm works without it.
