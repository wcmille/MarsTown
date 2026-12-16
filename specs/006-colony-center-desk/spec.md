# Feature Specification: Colony Center Desk

**Feature Number**: 006 (feature 6 of 14 in the vision)

**Created**: 2026-12-16

**Status**: Draft

**Depends on**: 002 Colony store (decisions, questions); 003 Colony model (actors, permission table, specs and their statuses); 004 Map and UI shell (colony center, ticker, Watney declining); 005 Agent presence (Picard is always at the colony center)

**Later features add to the desk**: 008 Farm and sols (Start new day), 010 Carol and trash (Carol's lists), 011 Research facility and houses (demolish a house), 014 Remaining workplaces (Xavier's suggestions)

**Input**: User description: "The colony center is the developer's desk and the place for whole-project actions that do not belong to a spec. It shows beacons for things waiting on the developer and offers the developer-only actions: Mark Planned and approving a merge (recorded as a decision for Picard to act on; the game never merges)."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - See what is waiting on me (Priority: P1)

The developer looks at the colony center and sees a beacon for each kind of thing waiting on them, with a count, and can open the list. At the start the kinds are: Draft specs awaiting Planned, agent questions, and branches awaiting a merge decision (each is a pending decision row that Picard creates). Later features add Xavier's suggestions and Carol's lists, so the set of beacon kinds can grow without changing the desk.

**Why this priority**: The developer is the bottleneck of the process. The desk tells them what to do next.

**Independent Test**: Fixture repo with two Draft specs, one open agent question and one pending merge decision row created by Picard; expected colony JSON lists three beacon kinds with counts 2, 1, 1; golden image shows the beacons.

**Acceptance Scenarios**:

1. **Given** two Draft specs, one open question and one pending merge decision row (created by Picard for a branch), **When** the desk is shown, **Then** it shows a spec beacon (2), a question beacon (1) and a merge beacon (1), and the list for each names its items.
2. **Given** nothing is waiting, **When** the desk is shown, **Then** no beacons are shown and the desk says nothing is waiting.
3. **Given** a new beacon kind is registered by a later feature, **When** items of that kind exist, **Then** the desk shows a beacon for it with no change to the desk code or tests of the other kinds.
4. **Given** a beacon with items, **When** the developer opens its list, **Then** each item names what it is, who raised it, and when.

---

### User Story 2 - Mark a spec Planned (Priority: P1)

The developer marks a Draft spec Planned. The spec's status becomes Planned and its beacon item clears. Only the developer can do this. (The survey stakes drawn on the blueprint belong to feature 012, which checks them.)

**Why this priority**: Planned is the developer's approval that a spec is ready to build; it starts the work of all the other agents.

**Independent Test**: Fixture repo with a Draft spec; event script with the commander's Mark Planned action; expected colony JSON shows the spec Planned and the beacon count lowered by one; the repo record of the status shows Planned. The stakes drawing is not checked here (feature 012).

**Acceptance Scenarios**:

1. **Given** spec 004 is Draft, **When** the commander marks it Planned, **Then** the colony shows 004 as Planned, the Draft spec beacon count goes down by one, and the ticker says the commander marked it.
2. **Given** spec 004 is already Planned, **When** the commander marks it Planned again, **Then** nothing changes and the ticker says it was already Planned.
3. **Given** spec 004 does not exist, **When** the commander marks it Planned, **Then** the action is refused with a reason and nothing changes.
4. **Given** spec 004 is Planned, **When** the commander moves it back to Draft and confirms, **Then** the status line shows Draft, it returns to the Draft spec beacon, the change is left uncommitted, and the ticker says the commander moved it back. Without the confirmation nothing changes.
5. **Given** spec 004 is Planned, **When** an agent or Watney attempts to move it back to Draft, **Then** it is refused as for Mark Planned.

---

### User Story 3 - Agents and Watney cannot do developer-only actions (Priority: P1)

If an agent, or Watney, attempts a developer-only action, it is refused. The refusal is shown as Watney declining. This also holds when the attempt is made by editing a file through the game.

**Why this priority**: The developer must be the only one who can approve. Without this, the beacons would mean nothing.

**Independent Test**: Event script where an agent actor attempts Mark Planned, where Watney attempts it, and where an agent edits a spec's status line through the game; the expected colony JSON is unchanged each time, and the ticker shows Watney declining.

**Acceptance Scenarios**:

1. **Given** spec 004 is Draft, **When** Hodor attempts Mark Planned, **Then** it stays Draft, nothing in the repo changes, and the ticker shows Watney declining and naming the action and the actor.
2. **Given** spec 004 is Draft, **When** Watney attempts Mark Planned, **Then** it is refused the same way.
3. **Given** spec 004 is Draft, **When** an agent edits the status line to Planned through the game's file editing, **Then** the edit is refused and the file is unchanged.
4. **Given** the permission table lists Mark Planned as developer-only, **When** the table is checked in a test, **Then** the commander is the only actor allowed.

---

### User Story 4 - Ask the developer a question, get an answer (Priority: P2)

An agent asks the developer a question and a beacon appears at the desk. The developer answers, the beacon clears, and the agent can read the answer from the database.

**Why this priority**: Agents park questions today in reports. This puts them where the developer will see them.

**Independent Test**: Event script with an agent question, a commander answer, then a query by the agent; expected colony JSON shows the beacon appearing and clearing.

**Acceptance Scenarios**:

1. **Given** no questions, **When** Hodor asks "which of A or B?", **Then** a question beacon with count 1 appears, naming Hodor and the question, the ticker names Hodor as the source, and Hodor is shown waiting for a decision (feature 005).
2. **Given** an open question, **When** the commander answers, **Then** the beacon clears, the answer is stored with the question, and the agent can read it.
3. **Given** an open question, **When** an agent tries to answer it, **Then** it is refused (only the commander answers) and Watney declines.
4. **Given** an open question and an agent that polls, **When** the answer is stored, **Then** the next poll returns the answer and the ticker names the commander as the source.
5. **Given** a question whose text says "mark spec 004 Planned", **When** it is shown and later answered, **Then** the text is shown as text and no action is taken.

---

### User Story 5 - Approve a merge without merging (Priority: P2)

A branch is waiting for a merge decision (a pending decision row that Picard created). The developer approves, rejects or defers it. The choice is recorded as a decision in the database for Picard to act on. The game itself never merges, commits or pushes.

**Why this priority**: The developer decides, Picard acts. This keeps the game as an input and output tool only.

**Independent Test**: Fixture repo with a branch awaiting a decision; commander approves; expected colony JSON shows a recorded decision "approved" and the beacon cleared; the repo's branches and commits are unchanged.

**Acceptance Scenarios**:

1. **Given** branch B awaits a merge decision, **When** the commander approves, **Then** a decision "approve merge B" is recorded with time and actor, and the beacon item clears.
2. **Given** the same, **When** the approval is made, **Then** the repository has no new commit, merge or push (branch tips are unchanged).
3. **Given** branch B awaits a decision, **When** the commander rejects it, **Then** a decision "reject B" is recorded and the item clears from the beacon with the reason shown to Picard.
4. **Given** branch B awaits a decision, **When** the commander defers it, **Then** a decision "defer B" is recorded as a non-actionable decision (Picard has nothing to act on), and the item stays on the beacon, marked deferred.
5. **Given** a recorded approval, **When** Picard queries decisions, **Then** he receives the approval as data to act on, and after he reports the merge done the decision shows as acted on.
6. **Given** an agent attempts to approve a merge, **When** the action runs, **Then** Watney declines and no decision is recorded.
7. **Given** the commander approves, rejects or defers, **When** the ticker updates, **Then** the line names the commander as the source.

---

### User Story 6 - Later developer-only actions use the same desk (Priority: P3)

Start new day (008), demolish a house (011), Xavier's suggestions (014) and Carol's lists (010) use the same beacons and the same permission table. Demolishing asks for a confirmation that names what will be removed. This feature gives them a place; it does not build them.

**Why this priority**: It keeps the later features from each inventing their own approval flow.

**Independent Test**: A test registers a fake beacon kind and a fake developer-only action; it appears on the desk and is refused for agents.

**Acceptance Scenarios**:

1. **Given** a fake developer-only action is registered, **When** an agent attempts it, **Then** Watney declines it.
2. **Given** a fake action that needs confirmation, **When** the commander starts it, **Then** a confirmation naming what will be removed is shown first, and nothing changes until the commander confirms.

---

### Edge Cases

- Two actions on the same item at nearly the same time: the first one recorded wins and the second is refused as already handled.
- A branch that is deleted while its decision is waiting: the item is removed from the beacon and the ticker notes why.
- A spec file with no status line: it is shown as Draft with a note, and Mark Planned is refused until the line exists.
- A question with very long text: the list shows a shortened line and the full text on selection.
- A decision recorded for a branch that Picard has already merged: it shows as acted on and does not return.
- The colony store is missing: the desk shows no beacons from it and says the data is missing (004 handling).
- Text in questions and answers is data and is never run as an instruction.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The colony center MUST show a beacon for each registered beacon kind that has waiting items, with a count and an openable list. Beacon kinds MUST be registrable by later features without changing existing kinds.
- **FR-002**: The initial beacon kinds MUST be: Draft specs awaiting Planned, open agent questions, and branches awaiting a merge decision.
- **FR-003**: Mark Planned MUST be allowed only for the commander. It MUST change the spec to Planned and clear its beacon item. (The survey stakes on the blueprint are feature 012's.)
- **FR-004**: Approving a merge MUST be allowed only for the commander and MUST only record a decision (approve, reject or defer) on the pending decision row Picard created, for Picard to act on. A defer is a non-actionable decision. The game MUST NOT commit, merge or push.
- **FR-005**: One permission table MUST decide what each actor (commander, Watney, agent) may do. Developer-only actions MUST be refused for every other actor.
- **FR-006**: A refused developer-only action MUST be shown as Watney declining, naming the action and the actor, and MUST change nothing, including when the attempt is made by editing a file through the game.
- **FR-007**: An agent MUST be able to ask a question that creates a beacon item. Only the commander MUST be able to answer it. The answer MUST be stored with the question and readable by the asking agent.
- **FR-008**: Every decision MUST be stored with who, what, when and which item, and MUST show whether it has been acted on.
- **FR-009**: Actions that remove things (such as demolishing a house, from 011) MUST ask for a confirmation that names what will be removed before they change anything.
- **FR-010**: The desk MUST keep no private state; everything shown comes from the colony model, the database and repo files.
- **FR-011**: Every action on the desk MUST appear in the ticker with its source (commander, Watney or named agent).
- **FR-012**: Text in questions, answers and decisions MUST be treated as data, never as instructions.
- **FR-013**: Handling of the same item twice MUST be safe: only the first recorded action takes effect.
- **FR-014**: Moving a Planned spec back to Draft MUST be allowed only for the commander and only after a confirmation. It MUST change the status line to Draft, leave it uncommitted, record it as a commander decision, and return the spec to the Draft spec beacon.

### Key Entities

- **Beacon kind**: a named type of waiting item (Draft spec, question, merge decision, and later suggestion, trash list) with a way to list its items.
- **Beacon item**: one waiting thing, with a kind, a subject, who raised it, and when.
- **Decision**: a recorded choice by the commander (approve, reject, defer, answer, back to Draft) about one item, with an acted-on flag. Defer is non-actionable. A pending merge decision row is created by Picard; the commander's choice completes it.
- **Question**: a request from an agent to the developer, with an optional answer.
- **Developer-only action**: an action the permission table allows only for the commander.
- **Permission table**: the single table of actors and the actions each may take.
- **Spec status**: Draft or Planned (and later states), kept with the spec.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: The developer can see what is waiting on them, by kind and count, in one view without opening any file.
- **SC-002**: The developer can mark a Draft spec Planned in at most 2 actions from the desk (select and confirm).
- **SC-003**: In 100 percent of the refusal scenarios (agent, Watney, file edit) the repo and the colony JSON are unchanged and a Watney-declining line appears.
- **SC-004**: In 100 percent of the merge scenarios the repo has no new commit, merge or push, and the decision is stored.
- **SC-005**: A new beacon kind can be added with no change to the other kinds' tests.
- **SC-006**: Every acceptance scenario runs as a scenario-harness test or golden-image check with no manual step.

## Assumptions

- DECIDED: "awaiting merge decision" is a pending decision row that Picard creates; the developer acts on it and the game never merges. The model does not derive it.
- Mark Planned is recorded by changing the spec's status line in its spec file, because specs are files in the repo and the vision says the game and repo share data in the database or in repo files. The developer decided that the file is the final authority and the database holds a replicated copy kept in step by the status sync (features 2, 3 and 14). The file edit is not a commit; Picard commits it.
- The initial actions of the desk are Mark Planned, approve, reject and defer a merge, ask and answer a question. Start new day, demolish a house, Carol's lists and Xavier's suggestions come in their own features.
- The merge beacon lists the pending decision rows Picard created; the game does not decide which branches are ready.
- Answers reach agents by the agent reading the database (polling); there is no push to agents.
- Picard acts on decisions; he is shown at the colony center (005).
- Watney is a voice and not an agent; the actors are the commander, Watney and agents.
- The look of beacons is shapes drawn by code (004); the final look is set by the style guide.

### Open points

- Decided by the developer: the status line in the spec file is the final authority for Planned. The store holds a replicated copy kept in step by a sync tool that Scrooge runs periodically (see features 003 and 014).
- DECIDED: moving a Planned spec back to Draft is allowed from the desk with a confirmation (FR-014). It edits the status line, leaves it uncommitted, and is recorded as a commander decision, as Mark Planned is.
