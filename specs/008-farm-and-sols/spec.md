# Feature Specification: Farm and Sols

**Feature Branch**: `n/a (spec directory 008-farm-and-sols; no branch is created for a draft)`

**Created**: 2026-12-16

**Status**: Draft

**Input**: User description: "Feature 8, farm and sols: Start new day runs CodeMetrics, the farm is a gamified treemap (size = cyclomatic complexity, picture = code coverage), daily snapshots, stale handling."

## User Scenarios & Testing *(mandatory)*

Every scenario below is written to become a scenario-harness test (a small fixture repo, a script of events, the expected colony as JSON) or a golden-image check of the rendered farm. CodeMetrics is read through a small reader that tests fake, so no scenario runs the real tool.

### User Story 1 - The farm shows code health (Priority: P1)

The developer looks at the farm and sees greenhouses, one per piece of code, forming a treemap of the CodeMetrics report. A bigger plot means more complex code. A healthy, well-covered plot is green and thriving; a poorly covered one is red and weedy or has cracked glass.

**Why this priority**: The farm is the visible payoff of the feature and works from a single report, before any daily cycle exists.

**Independent Test**: Give the fake reader a fixed report and check the derived farm plots and, separately, a golden image of the farm.

**Acceptance Scenarios**:

1. **Given** a fake report with files A (complexity 40) and B (complexity 10), **When** the farm is derived, **Then** A's plot is larger than B's, in the ratio of their complexity.
2. **Given** file A with high coverage and file B with low coverage, **When** the farm is derived, **Then** A is marked healthy and B is marked broken.
3. **Given** the rendered farm, **When** a plot is healthy it shows crops in green, and when broken it shows weeds and cracked glass in red, so that the two differ by shape or texture, not by color alone.
4. **Given** a file with no coverage measurement, **When** the farm is derived, **Then** its plot is shown as not measured, never as broken.

---

### User Story 2 - Start a new day (Priority: P1)

The developer presses Start new day. The game runs CodeMetrics, re-reads its report, stores a dated snapshot of the derived colony, and advances the sol counter. Only the developer can do this.

**Why this priority**: Sols are the game's clock and the source of every later snapshot (including the time-lapse in feature 13).

**Independent Test**: Script a Start new day as the commander with a fake reader that succeeds; check the sol counter and the stored snapshot.

**Acceptance Scenarios**:

1. **Given** sol 3 and a fake reader that returns a new report, **When** the commander starts a new day, **Then** CodeMetrics is run once, the farm reflects the new report, a dated snapshot of the colony for sol 4 is stored, and the counter reads sol 4.
2. **Given** a snapshot exists for sol 4, **When** the snapshot is read, **Then** it contains the derived colony as JSON for that sol and its date.
3. **Given** Watney or a named agent attempts Start new day, **When** the permission table is checked, **Then** it is refused, no run starts and the counter is unchanged.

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

Each new day adds a dated snapshot, so later features can replay the colony. Snapshots are plain data in the repo or database, shared by all worktrees.

**Why this priority**: It feeds time-lapse (feature 13) but is not needed to see the farm today.

**Independent Test**: Script three days and check three snapshots with consecutive sol numbers.

**Acceptance Scenarios**:

1. **Given** three successful new days, **When** snapshots are listed, **Then** there are three, in sol order, each with its date.
2. **Given** one failed day between two successful ones, **When** snapshots are listed, **Then** the failed day left no snapshot and the sol numbers stay consecutive.

---

### Edge Cases

- The report contains a file that no longer exists in the repo: its plot is dropped or marked gone [NEEDS CLARIFICATION: when a reported file has been deleted since the report, does the farm drop the plot or show it as gone?].
- Cyclomatic complexity of zero or a missing value: the plot has a minimum visible size and is labeled.
- A very large report: the treemap still fits the farm area; very small plots are grouped.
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
- **FR-007**: Start new day MUST run CodeMetrics, re-read its report, store a dated JSON snapshot of the derived colony, and advance the sol counter by one, in that order.
- **FR-008**: If CodeMetrics fails, the game MUST keep the old report, mark the farm stale, not advance the day, store no snapshot, and say so in the messages.
- **FR-009**: A missing or stale report MUST show an empty or stale farm, never an error.
- **FR-010**: CodeMetrics MUST be read through a small reader interface that tests can fake; no test depends on the real tool.
- **FR-011**: The game MUST run CodeMetrics as a separate program in its own repository (`..\CodeMetrics`) and MUST NOT include its code.
- **FR-012**: Snapshots MUST be stored as dated JSON, shared by all worktrees of the repository, so the time-lapse feature can replay them.
- **FR-013**: The sol counter MUST be derived from stored data, not kept as private game state.
- **FR-014**: The farm MUST be the place for Wright's code quality work (the farm is Wright's workplace type); this feature shows the farm, not Wright's presence, which is feature 5's concern.
- **FR-015**: Where the CodeMetrics report gives coverage per file is [NEEDS CLARIFICATION: does the report carry coverage for every file, or only for some? The current report lists coverage in `hotspots.md` for the 40 riskiest files only, and lists unmeasured files as "not measured"].

### Key Entities

- **Report**: the CodeMetrics output as read by the reader: per-file complexity, coverage where measured, size, the commit and date of the run, and a staleness flag.
- **Plot**: a farm greenhouse for a file or group of files: size, health state, and a not-measured state.
- **Sol**: one game day, with a number and a date.
- **Snapshot**: the derived colony stored for a sol, as dated JSON.
- **Farm state**: fresh, stale, or empty.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: For any fixed fake report, the plot sizes are proportional to the reported complexity, and the same report always gives the same farm.
- **SC-002**: Each successful Start new day adds exactly one snapshot and advances the sol counter by exactly one; each failed one adds none and advances none.
- **SC-003**: With a failing or absent CodeMetrics, the game shows a farm (stale or empty) and no error screen in 100% of scripted cases.
- **SC-004**: A viewer can tell a healthy plot from a broken one in a grayscale golden image.
- **SC-005**: 100% of Start new day attempts by Watney or a named agent are refused with no effect.

## Assumptions

- CodeMetrics is a separate Python program in its own repository, `..\CodeMetrics`. It writes Markdown reports (`summary.md`, `hotspots.md`, `functions.md`, `classes.md`, `coupling.md`, `cycles.md`, `tests.md`) and an `index.html` next to them. The game reads the Markdown, never `index.html`.
- The report gives, per file among the 40 riskiest, size, complexity, branch coverage, line coverage and fast-test coverage, and lists files with no measurement as "not measured" with a reason. `summary.md` says when coverage was measured and flags it STALE at 30 or more commits old. Whether coverage is available for all files is an open point (see FR-015); this spec does not decide it.
- CodeMetrics can be run with options that skip its HTML output; the exact command is a planning matter.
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
- **Feature 5, Agent presence** (soft): Wright appears at the farm; the farm works without it.
