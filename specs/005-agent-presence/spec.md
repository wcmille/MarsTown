# Feature Specification: Agent Presence

**Feature Number**: 005 (feature 5 of 14 in the vision)

**Created**: 2026-12-16

**Status**: Done (2026-12-16): built; accepted by the developer 2026-12-16; US7 and the amendment T055-T059 (no sleeper beside an awake sibling) built 2026-12-16 and awaiting the developer's acceptance; amendment US8 and US9 (FR-024 to FR-027) built 2026-12-18; T054 checked 2026-12-21; owed: T046 the developer's approval (all candidates already promoted to Golden/ under the optimistic image policy), T048 walk in the game window, T067 the developer watches and accepts US8 and US9

**Depends on**: 002 Colony store (report template, events, shared views); 003 Colony model (place registry, agent definition files, actors); 004 Map and UI shell (drawing, roof cutaway placeholder)

**Input**: User description: "Agents report where they work with the explicit report tool and the map shows it: each agent appears at its place, idle agents sleep in their house, reports expire so a silent agent walks home and sleeps, Picard is always in the colony center, and an animation table with placeholders maps each state to an animation. Agents can ask whether another agent is already on a feature or worktree."

**Amended 2026-12-16** by the developer: "I would like agents to sleep inside their houses instead of on the ground in front of the house." and "I want the roof cut away if someone is in it, that's consistent with everything else." The change is User Story 7 and FR-017 to FR-023; the detail board is [docs/mockups/2026-12-16/sleeping.png](../../docs/mockups/2026-12-16/sleeping.png) (approved 2026-12-16; its panel 2, several sleepers in one house, is superseded: one figure per house). Tile numbers in this feature are in Watney coordinates (his data core is tile (0, 0)).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Watch an agent arrive at its work (Priority: P1)

An agent reports that it is starting work (for example, Hodor starts feature 004). The map shows the agent at the matching place: for Hodor, the building for that feature, with the agent animated as if welding and the roof cut away so the agent is visible.

**Why this priority**: Showing who is doing what, and where, is the first thing the developer wants from the game once the map exists.

**Independent Test**: In the scenario harness, start with a fixture repo and an empty event script, add one report event, and compare the expected colony JSON (Hodor at the feature 004 place, state "working") and a golden image.

**Acceptance Scenarios**:

1. **Given** Hodor is asleep in his house, **When** Hodor reports starting feature 004, **Then** the colony shows Hodor at the feature 004 building in state "working", and the building shows the roof cutaway placeholder with Hodor inside.
2. **Given** Hodor is working at feature 004, **When** Hodor reports finishing, **Then** the colony shows Hodor walking home, then asleep in his house once the walk ends (see FR-005), and the building's roof closes; when the walk ends his house's roof is cut away with Hodor asleep inside (US7).
3. **Given** Floyd reports he is hunting bugs, **When** the colony is shown, **Then** Floyd stands at his workplace type if that place exists, and otherwise stays by his house (the alien site belongs to feature 009).
4. **Given** an agent whose definition names a workplace type the map does not yet have, **When** it reports, **Then** it is shown at its house with a note, not lost or hidden.
5. **Given** Hodor is working at feature 004 and has an open question for the developer (feature 006), **When** the colony is shown, **Then** Hodor is in state "waiting for a decision" at the building, and when the developer's answer is stored he returns to "working".
6. **Given** Wright's definition lists two workplace types (farm and architecture place), **When** Wright reports naming the farm, **Then** he is shown at the farm; when he reports naming the architecture place, he is shown there.

---

### User Story 2 - Silent agents go home (Priority: P1)

Reports expire. If an agent has not reported for the expiry time, the colony shows it walking home and then sleeping, so a crashed or abandoned agent does not stay at its place forever.

**Why this priority**: Without expiry the picture lies. It is the main reason the game can be trusted.

**Independent Test**: An event script with timestamps and a clock set by the test; expected colony JSON before and after the expiry time.

**Acceptance Scenarios**:

1. **Given** Hodor reported at time T and the expiry is E, **When** the time is T plus E minus one second, **Then** Hodor is still working at the building.
2. **Given** the same report, **When** the time is T plus E, **Then** Hodor is shown walking home, and when the walk ends (the walking time after T plus E) he sleeps in his house.
3. **Given** Hodor reports again before expiry, **When** the time passes T plus E, **Then** Hodor is still working (the new report restarts the time).
4. **Given** an expired agent, **When** it reports again, **Then** it walks from its house to the place and works.

---

### User Story 3 - Idle agents sleep, Picard stays at the center (Priority: P2)

Agents with no live report sleep in their houses (inside, with the roof cut away: User Story 7). Picard, the orchestrator, is always in the colony center and never goes home or expires.

**Why this priority**: These are the resting states. Every other state returns to them.

**Independent Test**: A fixture repo with agent files and no events; expected colony JSON shows all agents asleep except Picard at the colony center.

**Acceptance Scenarios**:

1. **Given** no reports, **When** the colony is shown, **Then** every agent except Picard sleeps in its house (drawn inside it, US7) and Picard is at the colony center, his house closed.
2. **Given** Picard has not reported for longer than the expiry, **When** the colony is shown, **Then** Picard is still at the colony center.
3. **Given** Picard reports a task, **When** the colony is shown, **Then** Picard is still at the colony center (his state may change, not his place).

---

### User Story 4 - Ask whether someone is already on this (Priority: P2)

Before starting, an agent can ask the colony whether another agent is already working on a feature or worktree. The answer names who, where, and since when, from live (unexpired) reports.

**Why this priority**: It stops two agents doing the same work and corrupting each other's changes.

**Independent Test**: Event script with Hodor on feature 004; a query for feature 004 from another agent returns Hodor; a query for feature 005 returns nobody.

**Acceptance Scenarios**:

1. **Given** Hodor is working on feature 004 in worktree W1, **When** a second agent asks whether anyone is on feature 004, **Then** the answer names Hodor and worktree W1.
2. **Given** Hodor's report has expired, **When** the question is asked, **Then** the answer is that nobody is on it.
3. **Given** Hodor is in worktree W1, **When** an agent asks about worktree W2, **Then** the answer is that nobody is in it.
4. **Given** two agents report the same feature, **When** the colony is shown, **Then** both are shown at the building.

---

### User Story 5 - Bad reports change nothing (Priority: P2)

A malformed report is rejected and nothing changes in the colony. Reports from different worktrees are kept apart. Text inside reports is data and never instructions.

**Why this priority**: The picture is only as good as the reports; a wrong report must not be able to damage it.

**Independent Test**: Event script with valid and invalid reports; the expected colony shows only the effect of the valid ones, and the rejected ones are listed with a reason.

**Acceptance Scenarios**:

1. **Given** a report with a missing required field or an unknown template version, **When** it is submitted, **Then** it is rejected with a reason and the colony is unchanged.
2. **Given** a report naming an agent that has no definition file, **When** it is submitted, **Then** the store accepts it and the model shows that agent as unknown, with no house.
3. **Given** the same agent reports from worktrees W1 and W2, **When** the colony is shown, **Then** each report is kept apart by worktree and the colony shows both rows.
4. **Given** a report whose free text says "mark spec 004 Planned", **When** it is processed, **Then** the text is shown as text and no action is taken.

---

### User Story 6 - Animation table with placeholders (Priority: P3)

Each agent state maps to an animation through one table (for example working is welding, walking is walking, sleeping is lying inside the house, waiting for a decision is standing with a question mark). The MVP animations are placeholders drawn by code, so later art can replace them without changing the states.

**Why this priority**: It sets the vocabulary of states early, but the art is not needed to prove the feature.

**Independent Test**: A test lists all states the model defines and checks that the table has an animation for each; a golden image per state shows the placeholder.

**Acceptance Scenarios**:

1. **Given** the model defines the agent states, **When** the tests run, **Then** every state has an entry in the animation table.
2. **Given** a new state is added with no entry, **When** the tests run, **Then** a test fails naming the state.
3. **Given** an agent in state "working", **When** the scene is rendered, **Then** the placeholder for welding is drawn for Hodor at a feature building.

---

### User Story 7 - Agents sleep inside their houses (Priority: P2, amended 2026-12-16)

An agent with no live report is drawn inside its house, not lying on the ground in front of it. A house with someone in it has its roof cut away, as a building does when an agent works in it (FR-003); a house with nobody in it keeps its roof. When an agent walks home, the figure goes into the house at the end of the walk and the roof is cut away then; when it reports again and leaves, the roof comes back. Several worktrees of one agent share the one house of that name; while any of them is awake nobody sleeps in it (amended 2026-12-16, FR-020), and when all are home the one sleeper lies inside.

**Why this priority**: it is the developer's decision of 2026-12-16 and makes houses consistent with every other building. The data is already right (005 has always said "asleep in its house"); only the drawing and one small rule for several worktrees change.

**Independent Test**: scene tests on colony JSON with presence rows (no store needed for the drawing); scenario tests on the store for the several-worktree rule; golden candidates after the mockup is approved.

**Acceptance Scenarios**:

1. **Given** Hodor has no live report, **When** the colony is shown, **Then** Hodor's figure lies on the floor inside his house, zZZ is above the open roof, the house shows the roof cutaway (the dashed amber open roof line of FR-003) and nothing lies in front of the house.
2. **Given** a house with nobody inside (its agent is working, waiting or walking), **When** the colony is shown, **Then** the roof is on and there is no zZZ.
3. **Given** Hodor is walking home, **When** the colony is shown at any moment of the walk, **Then** the figure is outside on the way and the roof is on; **When** the walk ends (the row turns to sleeping), **Then** in that refresh the figure is inside and the roof is cut away, with no separate door step.
4. **Given** Hodor sleeps inside, **When** a new report starts his walk to a place, **Then** in that refresh the roof is back, the figure stands on the tile in front of the door and walks out.
5. **Given** two Hodors (worktrees W1 and W2), **When** W1 went home and W2 is still working, **Then** W1 has no row and the house of Hodor stays closed with nobody inside, while W2 works at its place (FR-020, amended 2026-12-16 by the developer: "if at least one Hodor is awake, no Hodors should be sleeping"; this supersedes the earlier reading in which W1 lay inside for 60 minutes); a W1 still walking home is drawn walking until its walk ends and then has no row; **When** both are home, **Then** the house shows one sleeper with the tag zZZ (one figure per house, decided 2026-12-16).
6. **Given** Picard (colony center only), **When** the colony is shown at any time, **Then** his house is never opened and no figure of his is inside.
7. **Given** an agent awake at its house with a note (its workplace type is not on the map yet, US1.3 and US1.4), **When** the colony is shown, **Then** it stands in front of the house as before and the roof is on.
8. **Given** the mouse is over a house or over a sleeper, **When** the tooltip shows, **Then** it reads as FR-022 and no text shows on the map when the mouse is elsewhere.
9. **Given** an unreadable house (its agent file has no name), **When** the colony is shown, **Then** it keeps its dashed look and is never opened.
10. **Given** a stale colony, **When** a house with a sleeper is shown, **Then** the stale hatch and tag are drawn over the open roof and the sleeper over them.

---

### User Story 8 - Agents walk smoothly (Priority: P3, amended 2026-12-18)

A walking figure moves steadily and steps, with a few animation frames; it need not be seamless.

**Acceptance Scenarios**:

1. **Given** an agent walking, **When** drawn at two times a quarter second apart with no data refresh between them, **Then** the figure has moved along its path in proportion to the time.
2. **Given** an agent walking, **When** drawn through one step cycle, **Then** the figure shows more than one pose, and the same time always gives the same pose.

---

### User Story 9 - Every agent has its own spot (Priority: P2, amended 2026-12-18)

Except in the agent houses, the developer sees how many agents are doing something because no two share a spot.

**Acceptance Scenarios**:

1. **Given** two agents, or two worktrees of one agent, at one building, office, the data core, the colony center, the farm or an alien site, **When** drawn, **Then** their figures stand at different tx, ty points inside that place.
2. **Given** one agent at a place, **When** drawn, **Then** it stands where it stood before this story.
3. **Given** a house, **When** drawn, **Then** 005 US7 is unchanged (one sleeper inside).
4. **Given** the same colony, **When** drawn twice, **Then** every figure has the same spot.

---

### Edge Cases

- The developer opens the game after a long time with old reports: all agents show as asleep (expired), not as working.
- Two worktrees with the same agent name working at once: both rows exist; the map shows both figures, told apart by worktree label.
- An agent reports a feature that has no spec: the report is accepted if valid. No building is invented.
- An agent reports Picard's name: Picard's place does not change.
- The database is missing or unreadable: agents are shown asleep (inside their houses, US7) and the map says the presence data is missing (see 004 stale and missing handling).
- Several worktrees of one agent while at least one is awake, walking or waiting (amended 2026-12-16): no sleeping row exists for any other worktree and the house stays closed; a worktree that walks home is drawn walking, and when its walk ends it has no row (it does not appear inside the house). Once every worktree is home the agent has the one sleeping row below.
- SUPERSEDED 2026-12-16 (the 60-minute sleeper rows of D2, see FR-020): several worktrees of one agent asleep in its house: one figure is drawn, the first sleeping row in worktree-path order (a row with no path first); the tag is zZZ (US7, FR-020).
- A house with more than one figure inside when one of them wakes: the roof returns only when no figure is inside (FR-018).
- An agent with no presence rows at all (an older colony JSON): drawn as 004 draws it, standing at its house, unchanged by US7 (decision D3, research R14).
- An agent whose house is not drawn (Watney has none; an agent with no house on the map): nothing is drawn inside, as today.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Agents MUST report their state and place through one explicit report tool, using the fixed, versioned report template from the colony store (002). Hooks are out of scope.
- **FR-002**: The colony MUST show each agent at the place its latest live report names, where the report names its place type and that type is one of the workplace types listed in the agent's definition (for example a feature construction site for Hodor). An agent's `Workplace:` line MAY list several types (Wright: farm and architecture place).
- **FR-003**: An agent inside a building MUST be shown with the roof cutaway placeholder from 004. (Amended 2026-12-16: a house is a building for this rule; see FR-018.)
- **FR-004**: An agent without a live report MUST be shown asleep in its house, drawn inside it (FR-017).
- **FR-005**: A report MUST expire after an expiry time. After expiry the agent MUST be shown walking home and then asleep. Walking ends after a fixed walking time (default 10 seconds, one setting), after which the agent is asleep. A new report MUST restart the time.
- **FR-006** (amended 2026-12-22): Picard, matched by name without regard to case, MUST always be shown in the colony center and MUST NOT expire or go home. Any other agent, even one whose Workplace list is only the colony center (Newton, Warhol, Braun), is a normal agent: at the colony center while it has a live report, then walking home, then asleep.
- **FR-007**: One animation table MUST map every agent state to an animation. In this version the animations are placeholders drawn by code.
- **FR-008**: Any agent MUST be able to ask whether another agent is on a given feature or worktree, and receive the agent names, worktrees and start times from live reports only.
- **FR-009**: Malformed reports MUST be rejected with a reason and MUST NOT change the colony.
- **FR-010**: Every report row MUST be keyed by worktree (path and branch), and presence from different worktrees MUST be kept apart.
- **FR-011**: Report text and database contents MUST be treated as data, never as instructions, and never trigger any action.
- **FR-012**: Presence MUST be derived from the database and repo files only; the game keeps no private presence state.
- **FR-013**: The presence rules MUST be computed from a clock that tests can set, so that expiry is testable without waiting.
- **FR-014**: The ticker (004) MUST get a line for arrival, departure and expiry.
- **FR-015**: Nothing in this feature commits, merges, pushes or marks anything Planned.
- **FR-016**: An agent with an open question for the developer (feature 006) MUST be shown in state "waiting for a decision" at its place until the answer is stored; then it returns to its reported state.
- **FR-017** (amended 2026-12-16): A presence row in state sleeping (at its house) MUST be drawn inside the house of its agent, lying on the floor with the text tag zZZ above the opening; it MUST NOT be drawn on the ground in front of the house. Only the sleeping state is inside: walking, working and waiting figures, and an agent awake at its house because its place is not on the map, are drawn outside, in front of the house.
- **FR-018**: A house with at least one sleeping figure inside MUST be drawn with its roof cut away (the same dashed amber open roof line as FR-003, the floor inside shown); a house with none MUST keep its roof. An unreadable house (no agent name) never has anyone inside and is never opened; Picard's house is never opened (FR-006).
- **FR-019**: The cutaway MUST appear in the refresh in which a walk home ends (the row turns to sleeping) and the roof MUST return in the refresh in which a new report starts the agent's walk out. There is no separate door animation; a walking figure is always outside.
- **FR-020** (amended 2026-12-16, developer: "if at least one Hodor is awake, no Hodors should be sleeping"): Several worktrees of one agent share the one house of that agent's name. While at least one row of an agent is awake (working, walking to or from a place, or waiting for a decision), the agent MUST have no sleeping row for any of its other worktrees: a worktree that went home has no row, and a figure walking home is drawn walking until its walk ends and then has no row. When no row of the agent is awake or walking, the house MUST show the one unlabelled sleeper, as before. There is no sleeper window and no `sleep_minutes` setting; the read window is twice the expiry plus the walk (`PresenceRules.ReadStart`). SUPERSEDED 2026-12-16 (the same day, by the line above): "each worktree whose walk home ended less than the sleeper window ago (default 60 minutes after the walk ended; one setting `sleep_minutes` in the existing `settings` table) MUST keep a sleeping row (labelled by branch as FR-010 labels do) while a sibling is awake". The map still draws one sleeping figure per house, never several (developer, 2026-12-16: "There's only ever one agent in a sleeping."): the first sleeping row of the agent in worktree-path order (a row with no path first), with the tag zZZ.
- **FR-021**: The sleeping state MUST differ from a closed house without color (open dashed roof line and the zZZ text), as the other states do (004 FR-016).
- **FR-022**: Text that names an object shows only while the mouse is over it (the hover-only rule 004 and docs/style-guide/map.md carry from 2026-12-16): a house with a sleeper reads "<Agent> · asleep"; the sleeper figure reads "<Agent> · <branch> · <worktree path>" of the row it draws (a sleeper with no worktree reads "<Agent> · asleep"); an empty house reads "<Agent>". The zZZ tag is a state tag, not hover text, and always show.
- **FR-023**: The stale hatch and tag of a stale colony MUST stay visible over an open roof, and the sleeper is drawn over them; the unreadable mark (dashed look, "?") does not change.
- **FR-024** (amended 2026-12-18): A walking figure's position MUST follow the current time at every draw, not only at the data refresh, and it MUST show a short walk cycle of a few frames, a function of time only (FR-012, FR-013). This refines FR-007 and the placeholder animations.
- **FR-025** (amended 2026-12-18): Except inside agent houses, no two agents standing at a place (building, office, data core, colony center, farm, alien site) or in front of a house may share a tx, ty point, including several worktrees of one agent. Fractional tx, ty is allowed. A figure that is walking is on its way and is not bound by this; its walk starts and ends at spots. This supersedes 012 FR-019's "the agent's spot stays the lot's center" for two or more agents.
- **FR-026** (amended 2026-12-18): Spots MUST be assigned deterministically (rows ordered as the farm's: worktree path ordinal, a row with no path first, then agent name), lie inside the place, be ground points that turn with the view (004 FR-031), and each figure keeps its own hover label.
- **FR-027** (amended 2026-12-18): An agent alone at a place MUST stand where it stands today.

### Key Entities

- **Report**: one agent's statement of state and place, with template version, agent, worktree (path and branch), place type, place, state, time, and free text.
- **Presence**: the derived current picture of one agent in one worktree: place, state, since when, live or expired.
- **Workplace type**: one or more named in each agent's definition (the `Workplace:` line may list several); a report names which one it is for, and that decides which kind of place the agent goes to.
- **Agent state**: a named state (sleeping, walking, working, waiting for a decision) with one row in the animation table.
- **Sleeper**: a presence row in state sleeping, drawn as a figure inside its agent's house (US7); under FR-020 (amended 2026-12-16) an agent has a sleeper only when none of its worktrees is awake, so the data keeps one sleeping row per agent, and the map draws one per house. SUPERSEDED 2026-12-16: "the data keeps one per worktree".
- **Animation table**: the single mapping from state to placeholder animation.
- **Presence answer**: the reply to "is anyone on this feature or worktree?"

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: After a valid report, the map shows the agent at the right place on the next view refresh.
- **SC-002**: In expiry tests, an agent is shown present at the expiry time minus one second and walking home at the expiry time, in 100 percent of the scenarios.
- **SC-003**: 100 percent of the malformed-report scenarios leave the colony JSON identical to before.
- **SC-004**: The "is anyone on this?" answer matches the live reports in 100 percent of the scenarios, including expired and other-worktree cases.
- **SC-005**: Every agent state has an animation entry, checked by a test.
- **SC-006**: Every acceptance scenario runs as a scenario-harness test or golden-image check with no manual step.
- **SC-007**: In 100 percent of the US7 scenarios the figure is inside the house and the roof is cut away exactly when a sleeping row exists for that house, and no sleeping figure is ever drawn in front of a house; checked by scene tests and, after the developer approves them, by golden images.
- **SC-008** (amended 2026-12-18): For 1 to 12 agents at each kind of place, at all 8 views, the spots are all different (tests).

## Assumptions

- DECIDED: agent states are sleeping, walking, working and waiting for a decision (Picard is present at the colony center).
- DECIDED: the kind of place where an agent appears is named in `docs/Agent_Workplaces.md` (one line per agent; developer decision 2026-12-16, so the agent definition files stay unedited); a `Workplace:` line in an agent file, if present, takes precedence. This feature fixes the line format.
- The expiry time is a default of 30 minutes, adjustable in one place (see the open points).
- The model (003) owns the final list of agent states; the DECIDED line above is the current list.
- "Waiting for a decision" is triggered by an open question from that agent (feature 006); the question's answer ends it.
- The walking time (agent walking home before it sleeps) is a fixed default of 10 seconds in the same settings place as the expiry time; this value is a recommendation awaiting the developer.
- Places for Floyd, Wright, Carol, Belle, Scrooge and Xavier come from their own features (009, 008, 010, 011, 014). Until then those agents are shown by their houses with a note.
- Agents report only through the explicit tool; automatic hooks come later.
- Watney is not an agent and does not report presence.
- The animation art is placeholders (shapes drawn by code, no asset files); the sprite pipeline is feature 012.
- US7 draws the house cutaway with shapes (the building cutaway line), not a sprite; 012's cutaway sprite stays for buildings (research R11).
- DECIDED (developer, 2026-12-16): agents sleep inside their houses and the roof is cut away when someone is in it (US7, FR-017, FR-018).
- DECIDED (developer, 2026-12-16, "These look like we discussed. I approve."): the board, the sleeper window (60 minutes, FR-020; SUPERSEDED 2026-12-16, the window is withdrawn), the hover wordings (FR-022) and the cutaway's look; D2 yes, D3 leave. "There's only ever one agent in a sleeping.": one figure per house, so the board's panel 2 (several sleepers, the cap of 3 and the zZZ xN tag) is superseded.
- Picard's figure: the colony center is not drawn on the real map yet (research R13; once drawn by 004 US10 it stands at tile (0, 2), decided 2026-12-16), so today his figure stands beside his house; US7 does not change that and never puts him inside.

### Open points

- DECIDED: 30 minutes, one setting for all agents.
- DECIDED: both are shown; the second is not refused.
- DECIDED (developer, 2026-12-16): "if at least one Hodor is awake, no Hodors should be sleeping." While a sibling worktree is awake no sleeping row exists for the others; all home gives the one sleeping row; the 60-minute sleeper window and `sleep_minutes` are withdrawn (FR-020).
- SUPERSEDED 2026-12-16 (by the line above): D2 yes (several worktrees of one agent each keep a sleeping row for 60 minutes after going home while a sibling is awake). Still DECIDED: D3 no change (agents with no presence rows stay as 004 draws them).

## History

- 2026-12-21: Converged by Hodor: no new tasks. T054 checked after 004 T081: the presence, sleeping, workplace-figure and spot scene tests pass from `Layout` unchanged, and the first-row renders were promoted in 891c92c; no golden test is skipped. Still owed: T046, T048, T067 (the developer's).
- 2026-12-18: Amended after the developer's decisions (documents only, not built): smoother walking with a modest number of extra frames (US8, FR-024) and a separate spot for every agent outside the houses (US9, FR-025 to FR-027). Tasks T060 to T067.
- 2026-12-18: T060 to T066 built. A walk starts and ends on the agent's spot and does not move the agents standing there. No agent is drawn at the data core (only Watney lives there). Candidates: presence, hover-agent, hover-colony-center (the walking figure starts beside the agent at the building), spots-crowd, walk-frames; their tests are skipped by name.
- 2026-12-16: Planned. Built by Hodor in three rounds: T001-T025 (headless presence), then T016, T026, T027, T030 (ticker, placeholders, answer ends waiting), then T028, T031 (colony JSON contributor, folder presence source). Every acceptance scenario runs as a harness or scene test (SC-006); the presence golden image waits in `Golden/candidates/`.
- 2026-12-16: Amended after the developer's decisions "I would like agents to sleep inside their houses instead of on the ground in front of the house." and "I want the roof cut away if someone is in it, that's consistent with everything else." Added US7, FR-017 to FR-023, SC-007, edge cases and assumptions. The presence data is unchanged except one rule for several worktrees of one agent (FR-020, an extra read window and the `sleep_minutes` setting); the drawing changes: the figure inside the house, the house's roof cut away, the zZZ and count tags, hover text. Detail board `docs/mockups/2026-12-16/Sleeping.dc.html` and `sleeping.png` awaiting approval. New tasks T033 to T049 (Phase 10); the built tests and candidate images that change are listed in plan.md. Picard's figure at the colony center is a finding, not changed (research R13). Awaiting the developer's answers to D2 and D3 and his approval of the board.
- 2026-12-16: The developer approved the board ("These look like we discussed. I approve."), answered D2 yes and D3 leave, and said "There's only ever one agent in a sleeping.": a house draws one sleeper figure, never several. FR-020, FR-021, FR-022, US7.5 and the edge case now say one figure per house; the board's panel 2 (several sleepers, cap of 3, `zZZ xN`) is superseded; the data side keeps D2's sleeping row per worktree so a worktree that walks home does not vanish while a sibling works. Tasks T039, T040, T041, T043, T045 changed to match (no `sleeping-several` candidate, no `sleepers-3`/`sleepers-5` pins).
- 2026-12-16: US7 built by Hodor (T034 to T045, T047, T049): `sleep_minutes` (default 60) and the sleeper rows per worktree (D2) in the presence library; the sleeper drawn inside its house with the roof cut away (one figure, the first in worktree-path order), the hover texts, the grayscale check, deliberate-break pins for both sides. Built tests changed on purpose as plan.md lists them; scene pins refreshed only for the agent and house lines of the presence scenes, plus new `sleepers-1` and `sleepers-3`. Candidates in `Golden/candidates/`: new `sleeping-one`, `sleeping-arrival-walking`, `sleeping-arrival-inside`; regenerated `presence`, `workplaces-idle`, `workplaces-fallback`, `workplaces-findings`; no approved image changed. Every US7 scenario runs as a scene or store test (SC-007). Owed: T046 promotion, T048 the walk in the game window (the developer's check).
- 2026-12-16: two developer layout decisions, one change set (004 T081, T082): "The feature buildings should move +2 in the ty direction to allow more whitespace between those buildings and the Office Buildings" and "Colony center should be at 0,2 and the offices should move in the tx direction". In Watney coordinates: the first building row moves from ty 6 to ty 8 (`Layout.BuildingFirstY` 8; buildings at (3, 8) in rows of four at pitch 3); the first alien site, level with it, from (15, 6) to (15, 8); the colony center (2 by 2) from the proposed (-2, 0) to (0, 2); the audit office from (0, 2) to (4, 2) and the review office from (4, 2) to (8, 2) (the same 2-tile gap, +4 tx each); the farm (tx -6 to -3, top ty 4), the data core (0, 0) and the house row (ty 0) stay; the farm's depth becomes max(4, 3 x rows + 3). Effects here: agents walking to a feature's building, an office or the colony center end on tiles computed from `Layout`, so walk lines and the presence goldens move with them; no rule changes. Owed: T054.
- 2026-12-16: Amended after the developer said "if at least one Hodor is awake, no Hodors should be sleeping." While any worktree row of an agent is awake (working, walking, waiting), the agent has no sleeping row for its other worktrees: a worktree that went home has no row, and a figure walking home is still drawn walking (a Walking row is not Sleeping, so it is kept) until its walk ends, then has no row. All home: the one unlabelled sleeping row at the house, as before. The 60-minute sleeper window (FR-020, `settings.sleep_minutes`, `PresenceCalculator.WentHomeWithin`, `PresenceSettings.SleepMinutes`) is withdrawn and the read window is twice the expiry plus the walk (`PresenceRules.ReadStart`). US7.5, the edge cases, FR-020, Key Entities and the D2 decision lines are amended and the old text marked SUPERSEDED; plan, data-model, research R12, quickstart and the presence-library contract follow. Status kept as it is. New tasks T055 to T059 (code and tests, not yet built).
- 2026-12-16: Amendment built by Hodor (T055 to T059): `PresenceCalculator.Snapshot` keeps only the awake rows of an agent that has one; `WentHomeWithin`, `PresenceSettings.SleepMinutes`/`Sleep`/`DefaultSleepMinutes` and the `sleep_minutes` read are removed; `PresenceRules.ReadStart` is now minus twice the expiry minus the walk again. `SleeperScenarios` rewritten (US7.5 runs as a store scenario, SC-007); built tests changed on purpose: `SeveralWrightsTests` (expired Wright has no row) and `ExpiryScenarios.A_long_stint...` (back to the pre-D2 window); the `sleep_minutes` settings tests deleted. Four deliberate breaks each seen red. No scene test or golden image changed.
