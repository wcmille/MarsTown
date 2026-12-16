# Feature Specification: Agent Presence

**Feature Number**: 005 (feature 5 of 14 in the vision)

**Created**: 2026-12-16

**Status**: Built (2026-12-16), T001-T031; owed: golden approval T032, developer acceptance

**Depends on**: 002 Colony store (report template, events, shared views); 003 Colony model (place registry, agent definition files, actors); 004 Map and UI shell (drawing, roof cutaway placeholder)

**Input**: User description: "Agents report where they work with the explicit report tool and the map shows it: each agent appears at its place, idle agents sleep in their house, reports expire so a silent agent walks home and sleeps, Picard is always in the colony center, and an animation table with placeholders maps each state to an animation. Agents can ask whether another agent is already on a feature or worktree."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Watch an agent arrive at its work (Priority: P1)

An agent reports that it is starting work (for example, Hodor starts feature 004). The map shows the agent at the matching place: for Hodor, the building for that feature, with the agent animated as if welding and the roof cut away so the agent is visible.

**Why this priority**: Showing who is doing what, and where, is the first thing the developer wants from the game once the map exists.

**Independent Test**: In the scenario harness, start with a fixture repo and an empty event script, add one report event, and compare the expected colony JSON (Hodor at the feature 004 place, state "working") and a golden image.

**Acceptance Scenarios**:

1. **Given** Hodor is asleep in his house, **When** Hodor reports starting feature 004, **Then** the colony shows Hodor at the feature 004 building in state "working", and the building shows the roof cutaway placeholder with Hodor inside.
2. **Given** Hodor is working at feature 004, **When** Hodor reports finishing, **Then** the colony shows Hodor walking home, then asleep in his house once the walk ends (see FR-005), and the roof closes.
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

Agents with no live report sleep in their houses. Picard, the orchestrator, is always in the colony center and never goes home or expires.

**Why this priority**: These are the resting states. Every other state returns to them.

**Independent Test**: A fixture repo with agent files and no events; expected colony JSON shows all agents asleep except Picard at the colony center.

**Acceptance Scenarios**:

1. **Given** no reports, **When** the colony is shown, **Then** every agent except Picard sleeps in its house and Picard is at the colony center.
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

Each agent state maps to an animation through one table (for example working is welding, walking is walking, sleeping is sleeping, waiting for a decision is standing with a question mark). The MVP animations are placeholders drawn by code, so later art can replace them without changing the states.

**Why this priority**: It sets the vocabulary of states early, but the art is not needed to prove the feature.

**Independent Test**: A test lists all states the model defines and checks that the table has an animation for each; a golden image per state shows the placeholder.

**Acceptance Scenarios**:

1. **Given** the model defines the agent states, **When** the tests run, **Then** every state has an entry in the animation table.
2. **Given** a new state is added with no entry, **When** the tests run, **Then** a test fails naming the state.
3. **Given** an agent in state "working", **When** the scene is rendered, **Then** the placeholder for welding is drawn for Hodor at a feature building.

---

### Edge Cases

- The developer opens the game after a long time with old reports: all agents show as asleep (expired), not as working.
- Two worktrees with the same agent name working at once: both rows exist; the map shows both figures, told apart by worktree label.
- An agent reports a feature that has no spec: the report is accepted if valid. No building is invented.
- An agent reports Picard's name: Picard's place does not change.
- The database is missing or unreadable: agents are shown asleep and the map says the presence data is missing (see 004 stale and missing handling).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Agents MUST report their state and place through one explicit report tool, using the fixed, versioned report template from the colony store (002). Hooks are out of scope.
- **FR-002**: The colony MUST show each agent at the place its latest live report names, where the report names its place type and that type is one of the workplace types listed in the agent's definition (for example a feature construction site for Hodor). An agent's `Workplace:` line MAY list several types (Wright: farm and architecture place).
- **FR-003**: An agent inside a building MUST be shown with the roof cutaway placeholder from 004.
- **FR-004**: An agent without a live report MUST be shown asleep in its house.
- **FR-005**: A report MUST expire after an expiry time. After expiry the agent MUST be shown walking home and then asleep. Walking ends after a fixed walking time (default 10 seconds, one setting), after which the agent is asleep. A new report MUST restart the time.
- **FR-006**: Picard MUST always be shown in the colony center and MUST NOT expire or go home.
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

### Key Entities

- **Report**: one agent's statement of state and place, with template version, agent, worktree (path and branch), place type, place, state, time, and free text.
- **Presence**: the derived current picture of one agent in one worktree: place, state, since when, live or expired.
- **Workplace type**: one or more named in each agent's definition (the `Workplace:` line may list several); a report names which one it is for, and that decides which kind of place the agent goes to.
- **Agent state**: a named state (sleeping, walking, working, waiting for a decision) with one row in the animation table.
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

### Open points

- DECIDED: 30 minutes, one setting for all agents.
- DECIDED: both are shown; the second is not refused.

## History

- 2026-12-16: Planned. Built by Hodor in three rounds: T001-T025 (headless presence), then T016, T026, T027, T030 (ticker, placeholders, answer ends waiting), then T028, T031 (colony JSON contributor, folder presence source). Every acceptance scenario runs as a harness or scene test (SC-006); the presence golden image waits in `Golden/candidates/`.
