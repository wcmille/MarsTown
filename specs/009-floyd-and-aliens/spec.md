# Feature Specification: Floyd and Aliens

**Feature Directory**: `specs/009-floyd-and-aliens`

**Created**: 2026-12-16

**Status**: Done (2026-12-16): built; accepted by the developer 2026-12-16; amended 2026-12-16 (US6: a dead alien's body leaves when its fix is on main); US6 built (T059-T072), awaiting developer acceptance; amended 2026-12-18 (the first site's tx follows the last building column, FR-018), not built: built under 004 T089 and T090; amended 2026-12-20 (a green with a commit kills an open alien that had no red), built, awaiting developer acceptance

**Input**: User description: "Feature 9, Floyd and aliens: Floyd leaves his house and wanders the town looking for bugs, reports N bugs, N aliens attack him; an alien is wounded at red and dies at green; failing tests also show as aliens."

**Scope (re-scoped 2026-12-16)**: this feature was written before 002 to 006, 008, 010 and 012 were built. Several of its needs now exist. It no longer builds any store code (template v2 is built and accepted in 002), any new drawing path (it extends `MarsTown.Scene`, as 012 did) or the Start new day sequence (008 built it, with ports for this feature). It builds one headless library, `MarsTown.Aliens` (the projection of events into aliens, the 12-shape layout, a colony-JSON contributor and the lost-alien closer), one drawing slice in `MarsTown.Scene`, and the small hand-offs owed to 008. The audit with evidence is in [research.md](research.md) R0; the summary is under History. Every story below is kept, and each lists what is already built.

**Plain status of the aliens today**: the aliens exist as data but nothing draws one yet. Floyd's reports, the test results and Start new day give aliens, Floyd's hunt state and the `aliens` section of the colony JSON, which the game reads into its view; the lost-alien closer and 008's adapters are built. The scene still draws every agent that is not at a building at its house, and the site waits for the detail mockup.

## User Scenarios & Testing *(mandatory)*

Every scenario below is written to become a scenario-harness test (a small fixture repo, a script of events, the expected colony as JSON), a scene test on primitives, or a golden-image check of the alien attack site.

### User Story 1 - Floyd finds bugs and the aliens attack (Priority: P1)

Floyd leaves his house and wanders the town looking for bugs. When he reports that he found N bugs, N aliens appear at the alien attack site and attack him. The developer sees at once how many bugs are open.

**Why this priority**: This is the core of the feature and shows the developer the bug count without reading a report.

**Independent Test**: Script a Floyd report of three bugs in a fixture repo and check the colony has three open aliens and Floyd at the attack site.

**Already built**: the `bug_found` v2 report with `detail.count` and `detail.bugs` is accepted and checked by the store (002, `RecordKindTests`, `DecisionShapeTests`); the place type `alien-attack-site`, the object kind `alien` and Floyd's `Workplace:` line exist (003, `PlaceTypes`, `ObjectKinds`, `docs/Agent_Workplaces.md`); a report naming the site puts Floyd at the place id `alien-attack-site` in presence (005, `ColonyPlaceDirectory`); the ticker says "found a bug" (004). **Not built**: the projection into aliens and Floyd's hunt state, the layout, any alien drawing, and Floyd drawn at the site (004 and 005 draw an agent that is not at a building at its house; 005 US1 sc.3 left the site to this feature).

**Acceptance Scenarios**:

1. **Given** Floyd asleep in his house, **When** Floyd starts a hunt, **Then** Floyd is shown out of his house wandering the town.
2. **Given** Floyd hunting, **When** Floyd reports that he found 3 bugs, **Then** 3 aliens exist with state open, each tied to one bug, and Floyd is at the alien attack site.
3. **Given** Floyd reports that he found 0 bugs, **When** the colony is read, **Then** no alien exists and Floyd goes home.
4. **Given** 3 open aliens, **When** the scene is rendered, **Then** three alien shapes appear at the attack site and match the golden image.
5. **Given** Floyd reports that he found 20 bugs, **When** the scene is rendered, **Then** exactly 12 alien shapes appear at the attack site with a label reading 20, the data holds 20 aliens, and the render matches the golden image.

---

### User Story 2 - Aliens are wounded at red and die at green (Priority: P1)

An alien is wounded when its test is written and fails (red), and it dies when that test goes green. A green that names the fix commit also kills an alien whose red was never reported. Then Floyd, with no open aliens left, goes home.

**Why this priority**: It turns the Red-Green rule into something the developer can watch.

**Independent Test**: Script test results for one alien's test, red then green, and check its state at each step.

**Already built**: the `test_result` report (`source`, `outcome`, `results[]` with `result` red or green and an optional `bug` on red) is accepted and checked by the store (002); presence ignores the kind (005). **Not built**: the red and green transitions, the dead alien that fails again, Floyd going home, and the drawing of the wounded and dead shapes.

**Acceptance Scenarios**:

1. **Given** an open alien for bug B, **When** a failing test for B is reported (red), **Then** the alien's state is wounded and it is shown wounded.
2. **Given** a wounded alien, **When** the same test is reported green, **Then** the alien's state is dead and it is shown dead.
3. **Given** an open alien with no test yet, **When** a test result for another bug goes green, **Then** this alien stays open.
4. **Given** all of Floyd's aliens are dead, **When** the colony is read, **Then** Floyd goes home and sleeps.
5. **Given** a dead alien, **When** its test fails again, **Then** a new open or wounded alien is shown DECIDED: a new alien is created, linked to the dead one; the dead one stays in history.
6. **Given** an open alien for bug B with no red reported, **When** its test is reported green with a `commit`, **Then** the alien is dead with that fix commit; a green without a `commit`, or of an unrelated test and bug, leaves it open.
7. **Given** a green with a `commit` for a test with no alien yet in that worktree and branch, **When** a later report there names that test for a bug, **Then** the new alien is dead with that commit; a second report of the test, or a report after the test went red again, gives an open alien.

---

### User Story 3 - Failing tests are aliens too (Priority: P1)

Failing tests in the repo also show as aliens, so unfixed bugs do not vanish when a session ends. When a new session starts, the aliens from earlier sessions are still there. Failing-test aliens are current as of the last Start new day or the last agent report, whichever is later.

**Why this priority**: Without this, a bug would disappear from view as soon as Floyd's session ended.

**Independent Test**: Run a fixture repo with a failing test and no Floyd session; check an alien exists. Fix the test and check it dies.

**Already built (008)**: Start new day runs the fast tests, records the run as one `test_result` event (`source` `game`, agent `MarsTown`, `sol`, `outcome` `ok` or `unreadable`) and then calls an optional `ILostAlienCloser.Close()` once per good day, never on a failed day or a refusal; a throwing closer only adds a message (`NewDay.cs`, `Ports.cs`, `LostAlienCloserTests`, `TestResultEventTests`). **Partly built**: 008 records only the results of tests that already have an alien (`ITrackedTests`), so a red test with no alien never reaches the store. Sc.1 and FR-006 need the red result of every failing test recorded (see FR-015). **Not built**: the failing-test aliens, currency, stale, the closer itself, and the 008 adapters (008 T037).

**Acceptance Scenarios**:

1. **Given** a fixture repo whose test run has one failing test and no Floyd report, **When** the colony is derived, **Then** one wounded alien exists for that test (it is red, so it is wounded).
2. **Given** that alien and the test later goes green, **When** the colony is derived, **Then** the alien is dead.
3. **Given** an alien from a Floyd report in an earlier session and a new session, **When** the colony is read, **Then** the alien is still there with the same state.
4. **Given** a failing test that matches an alien Floyd already reported, **When** the colony is derived, **Then** there is one alien, not two. The match is by the test name that Floyd's report gives.
5. **Given** a failing test added after the last Start new day, **When** the colony is read before the next Start new day or report, **Then** no alien exists for it yet; after the next Start new day it does.
6. **Given** an open alien from a Floyd report that names no test and no matching test appears for a full sol (until the next Start new day), **When** the commander starts a new day, **Then** the alien is closed as "lost" and shown as closed, and the close is an event in its history.

---

### User Story 4 - Alien events are kept (Priority: P2)

Aliens are stored events with a state (open, wounded, dead). The history shows when each was found, wounded and killed, so the time-lapse and the messages can use it.

**Why this priority**: It is mostly the storage rule behind stories 1 to 3 and supports later features.

**Independent Test**: Script an alien from open to dead and check the event list and the current view.

**Already built**: the store keeps the events append-only and rejects malformed alien reports (002; sc.2 is covered there for the report shapes). **Not built**: the history of one alien as a list of events, read back through the store.

**Acceptance Scenarios**:

1. **Given** an alien that went open, wounded, dead, **When** its events are listed, **Then** there are three events in order with their times, and the current state is dead.
2. **Given** malformed alien data in a report, **When** it is written, **Then** it is rejected and no alien appears.

---

### User Story 5 - Each Floyd has his own attack site (Priority: P1)

Several Floyds can work at once, like several Hodors: one shared house, one agent name, told apart by their worktree. Each running Floyd gets his own alien attack site. The first site is at tile (15, 8) in Watney coordinates (Watney's data core is (0, 0); it was (15, 6) until 2026-12-16, see FR-018); each next site is down and left of the one before, so the developer sees at once which worktree's bugs are which. (Amended 2026-12-18: tx is one tile past the last building column, 15 with 4 columns, FR-018.)

**Why this priority**: with one shared site, two Floyds' aliens and attacks mix and the label adds them together.

**Independent Test**: script two Floyds in two worktrees, each reporting bugs; check two sites, each with its own aliens, label and Floyd.

**Already built**: aliens carry their worktree path and branch (FR-011), and the lost-alien closer works in one worktree. **Not built**: grouping by worktree, a hunt state per worktree, one `aliens` section entry per site, the site tiles and the drawing.

**Acceptance Scenarios**:

1. **Given** Floyd in worktree W1 reports 3 bugs and Floyd in worktree W2 reports 2, **When** the colony is read, **Then** there are two sites: W1's with 3 aliens and W2's with 2, each with its own count label and its own 12-shape cap, and each Floyd is at his own site.
2. **Given** two sites, **When** the scene is rendered, **Then** site 1 stands at tile (15, 8) and site 2 at tile (15, 13), down and left of site 1, and both match the golden image candidates.
3. **Given** three Floyds in three worktrees, **When** the colony is read, **Then** the sites are in worktree path order (the order 005 uses for its rows), the same input always gives the same order, and there is still one Floyd house.
4. **Given** a Floyd who has started a hunt and found nothing yet, **When** the colony is read, **Then** his site is listed with no shapes and no alien, and he is shown hunting.
5. **Given** two sites and Floyd in W1 with all his aliens dead and Floyd home, **When** the colony is read, **Then** site 1 is retired at once (no wait for a Start new day) and W2's site moves up to tile (15, 8).
6. **Given** more than six worktrees with aliens, **When** the scene is rendered, **Then** six sites are drawn and the sixth shows a label giving how many more sites there are and how many open and wounded aliens they hold; the data holds all of them.

---

### User Story 6 - A dead alien's body leaves when its fix is on main (Priority: P2)

Added 2026-12-16 (developer decision: "bug bodies disappear when those bugs have been committed to main", clarified: not all aliens, only the ones whose fix is committed to main). A dead alien stays drawn as a flat body until its own fix reaches main; then that one body disappears from the map. The rule is per alien, tied to that alien's own fix, never per site or per worktree: a Floyd with several dead aliens loses only the bodies whose fixes are on main.

**Why this priority**: it clears finished work from the map without waiting for the next day, and shows which fixes still wait to be merged.

**Independent Test**: script two dead aliens in one worktree, each with its own fix commit, and a fake main that holds only the first commit; check that only the second body is drawn.

**How an alien is tied to its fix**: by the `commit` on the green result that killed it (`detail.results[].commit` of the `test_result` that moved it from wounded to dead; research R18). That commit holds the fix. An alien that died without a commit gets one from a later green result with a `commit` for the same test in the same worktree, while it is that test's most recent alien there; until then it has no fix to look up and keeps its body (until the site is retired by the existing rule). Open, wounded, closed and stale aliens have no fix and are never touched.

**Already built**: the dead state and its flat posture, the rule that dead aliens are not counted, and the retire rule for a site with no open or wounded alien (at once, 2026-12-22). **Not built**: the `commit` field, the alien's link to it, the port that asks whether a commit is on main, and the hiding.

**Acceptance Scenarios**:

1. **Given** a dead alien whose fix commit is on main, **When** the colony is read, **Then** its body is not drawn and it is not among the site's shapes; it stays in the history (`AlienColony.Aliens` and the store events).
2. **Given** two dead aliens of one Floyd, the fix of the first on main and the fix of the second only on his branch, **When** the colony is read, **Then** only the second body is drawn (the mixed case).
3. **Given** a dead alien whose fix is not on main, and an open, a wounded, a stale and a closed alien, **When** main is read, **Then** every one of them is still drawn and the count label is unchanged.
4. **Given** a dead alien that died without a commit, **When** the colony is read, **Then** its body stays.
5. **Given** main cannot be read (no `main` or `master` branch, git missing, an error), **When** the colony is read, **Then** every body stays and nothing is reported as an error or a warning.
6. **Given** a site whose last bodies all left and its Floyd home, **When** the colony is read, **Then** the site is no longer listed (the retire rule of FR-019: no open or wounded alien is left at it).
7. **Given** a dead alien whose test fails again, **When** the colony is read, **Then** the new wounded alien is drawn; the dead one's body follows its own fix.
8. **Given** a dead alien that died without a commit and a later green result for its test in its worktree with a commit on main, **When** the colony is read, **Then** its body is not drawn.

---

### Edge Cases

- Floyd reports N bugs but a number is negative or not a whole number: the report is rejected.
- Floyd reports a very large N: the attack site shows a capped number of alien shapes with a count label; the count is exact in the data DECIDED: a fixed cap of 12 alien shapes plus an exact count label.
- Two worktrees see different failing tests: aliens are keyed by worktree, and each shows with its worktree and branch.
- The test run cannot be read: failing-test aliens are marked stale and existing aliens keep their state.
- A test is renamed: it is treated as a new test; the old alien stays until its own test goes green.
- Floyd is already out hunting when asked to hunt again: the second hunt is ignored; one hunt at a time, per worktree.
- Several Floyds: one Floyd is one worktree path, compared ignoring case as 005 compares them; the branch only labels him, "Floyd (branch)", as 005 labels several Hodors. Sites are ordered by worktree path, ordinal, the order 005 uses for its rows. A site changes tile only when a site before it appears (a path that sorts earlier) or is retired. DECIDED by the developer (2026-12-16): each Floyd has his own attack site, down and left of the first; "multiple Floyds is like multiple Hodors".
- More sites than the cap: at most 6 sites are drawn (a proposal, D10), the first six in order; the sixth shows a label such as "+2 more sites (7 aliens)", the number of open and wounded aliens in the hidden sites; the data holds every alien.
- A Floyd with no alien and not hunting has no site. A site that had aliens and now has none open or wounded, with its Floyd home, is retired at once (D11, decided by the developer 2026-12-22); its dead and closed aliens stay in the colony data; a hunting Floyd with no alien yet has a site with no shapes.
- A stale Floyd (a worktree whose presence has expired): 005 sends him home and asleep; his open and wounded aliens stay, so his site stays drawn with no figure until the aliens die or are closed. A worktree removed from disk keeps its site until its aliens are closed or dead and a Start new day has passed.
- Failing-test aliens recorded by the game's own run belong to the game's worktree path and get a site of their own, with no Floyd figure unless a Floyd presence row exists for that worktree.
- Two branches in one worktree path share one site (the branch shows in each alien's tooltip).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Floyd MUST leave his house when a hunt starts and MUST be shown wandering the town until he reports.
- **FR-002**: When Floyd reports that he found N bugs, exactly N aliens MUST appear at that Floyd's alien attack site (FR-017), each with state open, and he MUST be shown at that site under attack.
- **FR-003**: An alien MUST become wounded when a test for its bug is written and fails (red).
- **FR-004**: An alien MUST die when its test goes green. An open alien (no red reported) MUST die only when the green names a fix `commit`, matched as for a wounded one (test in the same worktree and branch, else bug id; the store accepts `bug` only on `red` today, so a reported green matches by its test). A green with a `commit` that arrived when no alien of its test existed MUST settle the alien of the first later `bug_found` naming that test in the same worktree and branch, unless the test went red in between. A green that had an alien to act on MUST NOT settle a later one.
- **FR-005**: When none of Floyd's aliens is open or wounded, Floyd MUST go home.
- **FR-006**: Failing tests in the repo MUST also show as aliens, so unfixed bugs persist across sessions.
- **FR-007**: A failing test and a Floyd-reported bug that refer to the same test MUST be one alien. A Floyd report MUST name the test for each bug once a test exists, and that name is how the two are matched. An open alien that has no matching test for a full sol MUST be closed as "lost" by Start new day.
- **FR-008**: Aliens MUST be stored as events with a state (open, wounded, dead); the current picture MUST come from a shared view over the events, and events MUST be append-only.
- **FR-009**: An alien's state MUST be shown by shape or posture as well as color, so that open, wounded and dead differ in a grayscale image.
- **FR-010**: The alien attack site MUST be the place for Floyd's work.
- **FR-011**: Aliens MUST be keyed by worktree (path and branch), like every row.
- **FR-012**: Alien reports MUST use the fixed, versioned report template; malformed reports MUST be rejected.
- **FR-013**: The game MUST NOT run Floyd or fix bugs itself; it only shows what Floyd and the tests report. It MUST NOT commit, merge or push.
- **FR-014**: When test results are missing or cannot be read, aliens MUST show as stale, never as an error and never as dead by default.
- **FR-015**: How the game learns of failing tests and green tests is DECIDED: both. An agent's explicit report is the quick signal; the game's own test run at Start new day (owned by feature 8) is the check, and when they disagree the game's run wins. Failing-test aliens are current as of the last Start new day or report. Feature 8 is built, so both signals exist. The game's run records the red result of every failing test, and the green result of each test that has an active alien (the plan's A2 and A5; this changes what 008 records, see Dependencies).
- **FR-016**: Each alien attack site MUST show at most 12 alien shapes, with a count label giving the exact number of open and wounded aliens of that site; the data MUST hold every alien.
- **FR-017**: Each Floyd MUST have his own alien attack site. One Floyd is one worktree path (compared ignoring case); aliens and the hunt state are grouped by it. Several Floyds share one house and the name Floyd, as several Hodors do (005, 003).
- **FR-018**: Sites MUST be ordered by worktree path (ordinal, as 005 orders its rows), the same input always giving the same order. Site k stands at tile (15, `Layout.AlienSiteFirstY` + 5k) = (15, 8 + 5k) (4 by 4 tiles and a 1 tile gap), so each next site is down and left of the one before. The first site's row is level with the first building row (`AlienSiteFirstY` equals `Layout.BuildingFirstY`); the developer's decision of 2026-12-16 ("The feature buildings should move +2 in the ty direction...") moves both from ty 6 to ty 8, so the first site's tile is (15, 8) (it was (15, 6); before the Watney coordinates it was (15, 0)); the change is the one constant task 004 T081. Sites stay at tx 15 and up, right of the buildings (tx 14 at most), so nothing meets; the cap of 6 sites reaches ty 36 at most (site 5: ty 33 to 36). Tiles are in Watney coordinates (2026-12-16; before that, every ty was 6 less: (15, 5k)). Amended 2026-12-18: the tx of every site is 3N + 3, N being the buildings per line of 004 FR-029 (15 while there are 6 agent houses or fewer), so tile (15, ...) here and in the scenarios holds for N = 4. Built under 004.
- **FR-019**: A site MUST be listed while its worktree has an open or wounded alien or its Floyd is hunting or at the site; with no open or wounded alien and Floyd home it MUST NOT be listed: it is retired at once, with no wait for a Start new day or a game test run (D11, developer decision 2026-12-22). Dead and closed aliens MUST stay in the colony data (`AlienColony.Aliens`) and the history but no longer keep a site listed. A colony with no site MUST draw nothing of the sites (R15 still holds).
- **FR-020**: At most 6 sites MUST be drawn (D10); the sixth MUST show the number of hidden sites and their open and wounded aliens; the data MUST hold every site and alien.
- **FR-021**: A Floyd MUST be drawn at his own site, found by matching his presence row's worktree to the site's worktree, not by a place id of his own; 003's place type `alien-attack-site` and 005's place id stay as they are. A Floyd whose worktree has no listed site is drawn at his house.
- **FR-022**: The lost-alien closer stays per worktree: it closes only the open aliens of the worktree whose store runs Start new day.

- **FR-023**: A dead alien's body MUST NOT be drawn once the commit its fix is tied to (FR-024) is on main (an ancestor of the local `main`, else `master`). The check is per alien; open, wounded, closed and stale aliens, and dead aliens whose fix is not on main or has no commit, MUST stay drawn exactly as today.
- **FR-024**: An alien's fix is the optional `commit` of the green result that killed it (a hex hash of 7 to 64 characters, allowed only on a `green` result). Floyd reports it after committing the fix (research R18). The alien keeps the commit of the green that killed it. A dead alien with no commit takes the `commit` of a later green result for its test in its worktree while it is that test's most recent alien there; this changes no state, history or count, and a commit once set is never replaced.
- **FR-025**: The question "which of these commits are on main" MUST be asked through a port in `MarsTown.Aliens` with a fake in tests, as the other git readers are ported; fast tests MUST NOT run git. The real reader runs only read-only git and is covered by a slow test.
- **FR-026**: When main cannot be read, every body MUST stay; there is no error, no warning and no stale mark (as with a store that cannot be read, which adds nothing).
- **FR-027**: A hidden body MUST stay in the history and in `AlienColony.Aliens`; only the site's alien list, its shapes and its listing change. The count label (open and wounded) is unaffected, and a site left with no alien and no hunting Floyd is no longer listed (FR-019).

### Key Entities

- **Alien**: one open bug: id, link to its bug and test, worktree, branch, source (Floyd report or failing test), and state.
- **Alien state**: open (reported, no failing test yet), wounded (its test is written and red), dead (its test is green), or closed as lost (no matching test for a full sol).
- **Hunt**: Floyd's search: a start, a report with N, and an end when he goes home; one at a time per worktree.
- **Attack site**: one per Floyd (worktree path): its aliens, his hunt state, its tile and its count label.
- **Bug report**: Floyd's report of N bugs with a description of each.
- **Test result**: the red or green outcome for a named test, used to move an alien; a green may carry the `commit` that holds the fix (FR-024).

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: For any scripted Floyd report of N bugs, the colony has exactly N open aliens.
- **SC-002**: In scripted scenarios, 100% of aliens go open to wounded on red and wounded to dead on green, and never skip a rule; the one exception is a green with a fix commit, which takes an open alien straight to dead (FR-004).
- **SC-003**: After a session ends, 100% of tests that failed at the last Start new day or in the last agent report still show as aliens in the next session.
- **SC-004**: The open, wounded and dead aliens can be told apart in a grayscale golden image.
- **SC-005**: The developer can read the number of unfixed bugs from the attack site at a glance, with no report.
- **SC-006**: With two or three Floyds at once, each site shows only its own worktree's aliens and its own count, the order is the same on every read, and no alien appears at two sites.
- **SC-007**: In a scripted case of two dead aliens with one fix on main, exactly one body is drawn, and no open, wounded, stale or closed alien ever disappears because of main.

## Assumptions

- Floyd's workplace type is the alien attack site, as stated in his agent definition's workplace.
- The test-first rule is the one in the constitution: a bug's test is written and seen to fail before the fix.
- A renamed test is a new test; no automatic linking between old and new names is attempted in the first version.
- Floyd's own work (finding and fixing bugs) is done by the Floyd agent, not by this feature. Floyd must report through the store as `docs/colony-report-template.md` says (a `bug_found` with count and bugs, `test_result` red and green); his definition file does not yet say so (research R12).
- Presence, walking and animation come from features 4 and 5; this feature adds the alien kinds and their states.
- MVP graphics are shapes drawn by code, with no asset files.
- DECIDED (plan, 2026-12-16, awaiting the developer's reply): the alien site is drawn only while an alien exists or Floyd is out hunting, so the empty colony and every approved golden image stay as they are (the farm is drawn only when it has data, as the precedent).
- The first alien site goes downward and right of the buildings (`docs/style-guide/map.md`, Growth directions), proposed at tile (15, 6), then (15, 8) from 2026-12-16 (Watney coordinates; level with the first building row); the next Floyds' sites go down and left of it at (15, 13), (15, 18) and so on (developer decision 2026-12-16; the town grows down and left, and a larger ty is down and left on screen). The concept board `colony.png` draws one site nearer the colony center; the style guide's text is followed, and the exact first tile is the developer's choice in the detail mockup. Amended 2026-12-18: tx is 3N + 3 (004 FR-030).
- Real fast-test runs are separate from slow tests; which tests count for aliens is decided in planning: the fast tests the game's run covers (feature 8 runs `Category!=Slow`).

## Dependencies

- **Feature 2, Colony store** (done, templates v1 and v2): the database, the report template and the write and query tools; aliens are stored events. The alien kinds are built there.
- **Feature 3, Colony model** (done): the place registry (the alien attack site), map-object kinds, the contributor hook and the scenario harness.
- **Feature 4, Map, UI shell and Watney's data core** (done): the map, the houses, the golden-image test command and the messages ticker.
- **Feature 5, Agent presence** (done): Floyd leaves his house, appears at the site and goes home (the walk and the place id are built; drawing Floyd at a non-building place is not). It keeps one row per agent and worktree path, labeled "Agent (branch)" when an agent has several, ordered by path; several Floyds are handled as several Hodors (no change to 005; the scene reads the row's worktree).
- **Feature 8, Farm and sols** (built T001-T036): owns the game's own test run at Start new day, which sets when failing-test aliens are current and calls the lost alien closer. This feature owes it three small edits (008 T037, the red-results change, and the contributor registration), each kept to the smallest change.
- **Feature 10, Carol and trash** (built; drawing owed): the pattern to follow for a headless library that adds a section to the colony JSON through the contributor hook. This feature registers its contributor beside Carol's.
- **Feature 12, Building visuals** (extends `MarsTown.Scene`; merged): the pattern for adding drawing to the scene and for golden candidates. The alien drawing is another part of that scene.

## History

- 2026-12-22: Developer decision: "an alien site that had aliens and now has none disappears". A site with no open or wounded alien and no Floyd out (hunting or at the site) is retired at once, replacing the D11 rule "retired after the next Start new day / game test run" (FR-019, US5 scenario 5, edge cases, data-model, plan D11, research). Built in `AlienSite.cs` and `AlienProjector.cs` (`lastGameRun` removed); the five landed-bodies tests that used a dead-only site now keep the site listed with an open alien.
- 2026-12-21: Converged. Every task but T073 is built; T073 (a) to (c) checked after 004 T081 (Scene and Game fast suites green, the seven alien goldens already re-approved at the first row ty 8 by 004). Owed: T073 (d), the quickstart 4b walk in the game window; the developer's acceptance of US6 and the 2026-12-20 amendment.
- 2026-12-18: Recorded the developer's decision that buildings per line grow with the number of agents; the alien sites move to stay one tile past the last building column (FR-018). Built under 004 T089 and T090; no task here. The second task numbered T071 is now T073.
- 2026-12-16: Created (Draft).
- 2026-12-16: Developer's decisions written into the spec as DECIDED lines.
- 2026-12-16: Planned and re-scoped against 003-006, 008, 010 and 012. Dropped as work: all store changes (template v2, the alien kinds, the presence-view skips and the documentation are built in 002), the private store gate and scenarios, the alien object kind and place type (003), the Start new day sequence and test run (008). Kept and reshaped: the projection, layout and closer in `MarsTown.Aliens`; a contributor in place of a separate JSON path; drawing as a new part of `MarsTown.Scene`; the 008 hand-offs. Added: record every red test (008 edit), Floyd drawn at the site, ticker verbs for `test_result` and `alien_closed`. Owed to the developer: the detail mockup, the site's tile, each golden candidate, and Floyd's reporting instructions (research R12). Nothing built yet.
- 2026-12-16: Data side built on hodor/009-floyd-and-aliens (T001-T026, T034, T035, T037, T038, the Agent_Project note of T036): `MarsTown.Aliens` (reader, projector, 12-shape layout, contributor, lost-alien closer), the scene's reader of the `aliens` section and two ticker verbs, the game's registration, and the 008 hand-offs (every red test recorded, T037's adapters in `MarsTown.Farm`). Developer decisions applied: the lost rule as the spec words it (closed at the first Start new day after the report, D6), the adapters in Farm (D8), Floyd's definition not edited (D7). Readings made while building: only Floyd's own `bug_found` makes aliens; a bug that names the test of an alien already fighting joins it (FR-007); a store that cannot be read adds no section and no warning; the game's record leaves out test names over 256 characters and caps at 200 results. Stopped at T027 (the mockup gate).
- 2026-12-16: Amended after the developer's decision "If there is more than one Floyd working, each Floyd will have its own Alien Attack site. Each attack site can be down and left of the first site" and his clarification "Multiple Floyds is like multiple Hodors". Added US5, FR-017 to FR-022, SC-006, edge cases; one Floyd is one worktree path (as 005 tells Hodors apart); sites at tiles (15, 5k), ordered by path; cap of 6 sites and a retire rule proposed (D10, D11). The built data side changes (tasks T041 to T049, the tests named there); the drawing tasks and the detail mockup (panel 8) carry the sites (T050 to T058). 003, 004 and 005 need no change.
- 2026-12-16: Built on hodor/009-floyd-and-aliens after the developer approved the board aliens.png with panel 8 (first tile (15, 0), pitch 5, cap of 6 sites with a "+N more sites" chip, the retire rule, order by worktree path): T041-T049 (hunt state and sites per worktree path, per-site layout and colony JSON, the scene's reader of sites and of the presence row's worktree), T027-T033 and T050-T057 (the site, the shapes by posture, the count label, Floyd's hits, the chip, each Floyd at his own site by worktree, hover names an alien's worktree and branch), seven golden candidates (one site, 3 open, 12 of 20, five states, Floyd at rest, two sites, three sites), the grayscale checks and the style guide. Readings: a site whose aliens a game run killed stays until the next day; a malformed site drops the whole section; the site index is in the object id (alien-site:k), part names stay fixed. Owed: the developer's approval of each candidate.
- 2026-12-16: The developer approved the 7 golden candidates (promoted to Golden/, their tests run). T039 and T058 walked: two Floyds in two fixture worktrees, rendered through the game's folder source with `marstown-game --render` and opened in the window. All 58 tasks ticked; awaiting the developer's acceptance.
- 2026-12-16: Amended after the developer's decision "bug bodies disappear when those bugs have been committed to main", clarified to "not all the aliens, just the ones that are associated with checkins to main". Added US6, FR-023 to FR-027, SC-007: a dead alien's body leaves the map once the fix commit named on its own green result is an ancestor of main; per alien, never per site; no commit or an unreadable main keeps the body; the retire rule is reused. Needs a new optional `commit` on a green result (002's template v2 amended, T059-T060), one line for Floyd in `docs/Agent_Project.md`, a port in `MarsTown.Aliens` and tasks T059 to T070. No mockup; no approved golden image changes (research R18). Awaiting the developer's answers to D13 to D15 (plan).
- 2026-12-16: Developer decision ("The feature buildings should move +2 in the ty direction to allow more whitespace between those buildings and the Office Buildings"): the first building row is at ty 8, so the first alien site (level with it) moves from (15, 6) to (15, 8) and site k to (15, 8 + 5k). One constant change owned by 004 T081; owed here: T073 (first numbered T071 by mistake) (re-render the alien candidates, pin check). No other behavior changes.
- 2026-12-16: US6 built on hodor/009-floyd-and-aliens (T059-T070): 002's test_result takes an optional `commit` on green (D13); `Alien.FixCommit`; `Project(rows, landed)` leaves dead aliens whose fix is on main out of the sites (they stay in the data and the count); `IMainHistory` and the read-only `GitMainHistory` (merge-base --is-ancestor), registered in the game's `FolderSource`; the game's green results carry the clean folder's HEAD (`IGitHead`, `FolderGitHead`, D14; used when 008's Start new day is wired). Squash and rebase merges keep the body until the site retires (D15). No drawing, mockup or golden change. Walked: two fixes on a side branch, only the first merged into main; the game drew the second dead body and not the first, count unchanged. Awaiting the developer's acceptance.
- 2026-12-16: US6 gap fixed (T071-T072): a green result with a `commit` for a test whose most recent alien in that worktree is dead with no fix commit gives that alien its fix commit (no change of state, history or count; a set commit is never replaced; a green with no commit, an alien that is not dead and a test with no dead alien are unchanged). Found when Floyd's 11 commitless kills, re-reported with commits, kept their bodies. Awaiting developer acceptance.
- 2026-12-20: A green result with a `commit` kills the matched open alien too (A4 amended, US2 sc.6): in another project 18 aliens got `bug_found` with a test and a later green with a commit, but no red, and stayed open. Greens without a commit are unchanged. Also 4 of the 18 had the green stored before the `bug_found` (US2 sc.7): such an orphan green now settles the first later report of its test. Awaiting developer acceptance.
