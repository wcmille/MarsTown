# Feature Specification: Farm and Sols

**Feature Branch**: `n/a (spec directory 008-farm-and-sols; no branch is created for a draft)`

**Created**: 2026-12-16

**Status**: In progress (2026-12-16); built T001-T030, T032-T037; owed: T016 (the developer's approval of the farm golden candidate), T031 (a Start new day button and run-in-progress indicator on the desk, which need an approved mockup)

**History**: 2026-12-16 Planned. 2026-12-16 T001-T015 built, paused by the developer before T017. 2026-12-16 resumed; T016-T036 built on hodor/008-farm-and-sols up to the items owed above; decisions recorded: the permission port takes the actor as a string, the folders are `Plots/` and `Days/`, small files are grouped only when there are two or more. 2026-12-16 the farm moved up and left of the buildings (developer layout decision, docs/style-guide/map.md "Growth directions"); its golden candidate was re-rendered and awaits approval again. 2026-12-16 009 built T037's adapters (`LostAlienCloserAdapter`, `TrackedTestsAdapter`, Farm now references MarsTown.Aliens) and changed the test-run record to every red result plus tracked greens (009 T018-T019, research R13).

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
2. **Given** no report has ever existed, **When** the farm is shown, **Then** it is empty and labeled as having no data, with no error.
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

### Edge Cases

- The report contains a file that no longer exists in the repo: its plot is dropped or marked gone DECIDED: the plot is dropped and the file is listed in the snapshot.
- Cyclomatic complexity of zero or a missing value: the plot is labeled.
- A very large report: the treemap still fits the farm area.
- CodeMetrics takes a long time: the day does not advance until it ends; the game stays usable and shows that a run is in progress.
- Start new day pressed twice quickly: the second press is ignored while a run is in progress.
- Snapshot write fails: the day does not advance.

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
- **SC-005**: 100% of Start new day attempts by Watney or a named agent are refused with no effect.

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
