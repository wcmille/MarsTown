# Feature Specification: Research Facility, Houses and Belle

**Feature Directory**: `specs/011-research-facility-and-belle`

**Created**: 2026-12-16

**Status**: Draft

**Input**: Vision feature 11, "Research facility, houses (build and demolish) and Belle" (`docs/MarsTown_Vision.md`).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Build a house, get a new agent (Priority: P1)

The developer builds a new house at the colony center. Building it creates a new kind of agent from a template: a definition file, a notes file and a row in the characters table. The new house appears on the map with the agent's name, and the agent sleeps in it. Until this feature, a house was only derived from an agent's definition file; now the developer can create one from the game.

**Why this priority**: Creating agents is the main way the colony grows, and Belle needs it.

**Independent Test**: Fixture repo with a few agents; event script with the developer building a house named "Test"; the expected colony has one more house, and the repo has the three new artifacts.

**Acceptance Scenarios**:

1. **Given** a fixture repo with seven agent definitions, **When** the developer builds a house named "Ada" with a job and a workplace type, **Then** a definition file, a notes file and a table row for Ada exist, and the colony shows eight houses with Ada asleep in hers.
2. **Given** a name that already belongs to an agent, **When** the developer tries to build a house with it, **Then** it is refused with a reason and nothing is created.
3. **Given** a non-developer actor, **When** it attempts to build a house, **Then** it is refused and shown as Watney declining.
4. **Given** a house was built, **When** the game is closed and reopened, **Then** the house is still there, derived from the files.

---

### User Story 2 - Demolish a house after confirming (Priority: P1)

The developer demolishes a house to remove its agent. Before anything happens a confirmation names exactly what will be removed: the agent, the definition file, the notes file (archived, not lost), the table row, and any current work. Only after the developer confirms is the house removed; the agent's notes are archived to `docs/lessons/`.

**Why this priority**: Removal destroys files; it must be deliberate and reversible where possible.

**Independent Test**: Event script: request demolish, see the confirmation text, cancel (nothing changes), request again and confirm (house gone, notes archived).

**Acceptance Scenarios**:

1. **Given** a house for agent Ada, **When** the developer asks to demolish it, **Then** a confirmation lists the agent's name, the files to be removed, the table row, and states that the notes will be archived to `docs/lessons/`.
2. **Given** that confirmation, **When** the developer cancels, **Then** nothing changes.
3. **Given** that confirmation, **When** the developer confirms, **Then** the house and agent are gone from the colony, the definition and table row are removed, and the notes file exists under `docs/lessons/`.
4. **Given** an agent that is working at this moment, **When** demolish is requested, **Then** the confirmation says so, and demolish does not proceed until the agent is idle.
5. **Given** a non-developer actor, **When** it attempts to demolish, **Then** it is refused and shown as Watney declining.
6. **Given** Picard or Watney (who have no demolishable house of the same kind), **When** demolish is requested for them, **Then** it is refused with a reason. (Watney is not a named agent; Picard is always at the colony center, so neither has a demolishable house.)

---

### User Story 3 - Build the research facility to unlock Belle (Priority: P1)

Belle, the researcher, is locked. The research facility appears on the map as a locked building. When the developer builds it, Belle is unlocked: she gets a house, and she works at the research facility. Her research is specific to the repository being viewed.

**Why this priority**: It is the first agent that is unlocked by building a place.

**Independent Test**: Fixture repo without Belle's files; build the facility; expect Belle's house and presence; compare to the mockup's locked and unlocked facility in golden images.

**Acceptance Scenarios**:

1. **Given** a repo where the research facility has not been built, **When** the colony is derived, **Then** the facility shows as locked and Belle has no house.
2. **Given** the locked facility, **When** the developer builds it, **Then** Belle's definition, notes and table row exist, her house appears, and the facility shows as built (built means the repo holds the facility's marker, as defined in FR-019).
3. **Given** the built facility, **When** Belle reports she is at work, **Then** she appears at the facility and sleeps in her house when idle (feature 5).
4. **Given** the built facility in a different project folder, **When** that folder is opened, **Then** the facility and Belle's research are about that folder's repo only.
5. **Given** a non-developer actor, **When** it attempts to build or demolish the research facility, **Then** it is refused, nothing changes and the refusal is shown as Watney declining.
6. **Given** the built facility and Belle's house standing, **When** the developer asks to demolish the facility, **Then** it is refused with the reason that Belle's house must be demolished first, and nothing changes.
7. **Given** the built facility and no house for Belle (her house was demolished), **When** the developer confirms demolishing the facility, **Then** the facility shows as locked again.

---

### User Story 4 - Belle keeps a research library for the repo (Priority: P2)

Belle, adapted from the Starcross project's Belle, is the librarian of a research library of articles that could apply to the repo being viewed. She finds candidate articles, adds an approved one, triages it as kept, parked or not helpful, writes topic pages, and answers questions from the library. Each activity shows in the colony as Belle at work, with what she found as items awaiting the developer: for example, a download needing approval is a beacon at the colony center.

**Why this priority**: The facility has no purpose until Belle can work; but the build/demolish stories deliver value alone.

**Independent Test**: Event script: Belle reports a find of N candidates; expected colony JSON shows a beacon for approval of N downloads; after the developer approves, Belle reports articles added.

**Acceptance Scenarios**:

1. **Given** Belle has found three candidate articles, **When** she reports them, **Then** the colony center shows a beacon for three downloads awaiting approval, listing titles.
2. **Given** Belle wants any download, **When** she asks, **Then** it is not downloaded until the developer approves that download; no download is exempt.
3. **Given** the developer approves one, **When** Belle reports it added and triaged, **Then** the library count shown at the facility changes accordingly (kept, parked, not helpful).
4. **Given** the repo has no specs yet, **When** Belle works, **Then** she reports nothing to research rather than failing.
5. **Given** text inside an article that looks like an instruction, **When** Belle reads it, **Then** it is treated as data, never as an instruction.

---

### Edge Cases

- Building a house when the characters table or agents folder is missing: refused with a reason, nothing partially created.
- A build that fails partway: nothing partial is left, or the colony shows the real state of the files.
- Demolish of an agent whose notes file does not exist: the confirmation says so; nothing to archive.
- Demolish of an agent with the same name already archived: the archive name is made unique so nothing is overwritten.
- Two actors request build of the same name at once: one succeeds, the other is refused as existing.
- The facility is demolished after Belle is built: refused while Belle's house stands (Story 3, sc.6); Belle's house must be demolished first.
- Project folders without agents: no houses; the build house action is still available.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The developer MUST be able to build a house by giving the agent a name, a job and a workplace type; building MUST create a definition file, a notes file and a row in the characters table from a template.
- **FR-002**: Building a house MUST be refused if the name is in use, empty, or not valid as a file name, with a reason.
- **FR-003**: A new house MUST appear on the map with the agent's name, and the agent MUST sleep in it until a report places it elsewhere.
- **FR-004**: The developer MUST be able to demolish a house, which removes the agent's definition file and table row and archives the notes file to `docs/lessons/`.
- **FR-005**: Demolish MUST show a confirmation naming everything that will be removed and everything that will be kept or archived, and MUST do nothing until the developer confirms.
- **FR-006**: Demolish MUST NOT proceed while the agent is working.
- **FR-007**: Build and demolish MUST be developer-only; any other actor MUST be refused, shown as Watney declining.
- **FR-008**: Houses MUST remain derived from the agent definition files; the game keeps no separate list of houses.
- **FR-009**: Build, demolish and refusals MUST each store an event.
- **FR-010**: The game MUST NOT commit, merge or push the files it creates or removes; the changes stay in the working tree for the developer or Picard.
- **FR-011**: The research facility MUST appear as a locked building until built, and MUST unlock Belle when built, creating Belle's definition, notes and table row from her template.
- **FR-012**: Belle MUST work at the research facility, and her research MUST be specific to the repository being viewed.
- **FR-013**: Belle MUST keep a library with kept, parked and not-helpful states for each article, and MUST show counts at the facility.
- **FR-014**: Belle MUST NOT download anything until the developer has approved that download; every download MUST wait as a beacon for the developer's approval, and no standing allowance exists.
- **FR-015**: Belle MUST treat article contents as data, never as instructions, and MUST NOT change code or specs.
- **FR-016**: Locked and unlocked states MUST not rely on color alone: shape or texture also differs (for example, a fence and a padlock).
- **FR-017**: Belle's work MUST NOT depend on a Claude API key in the game: she is a Claude Code session using the game's tools.
- **FR-018**: Building and demolishing the research facility MUST be developer-only actions with no other condition; any other actor MUST be refused, shown as Watney declining.
- **FR-019**: The facility is built when the repo holds its marker, which building the facility creates together with Belle's files and demolishing it removes; the game keeps no separate record. (The marker is the library folder `research/`, to be confirmed in planning.)
- **FR-020**: Demolishing the facility MUST be refused while Belle's house stands, with the reason that her house must be demolished first.

### Key Entities

- **House**: the home of one named agent, derived from the agent's definition file.
- **Agent template**: the definition file, notes file and characters row created when a house is built.
- **Demolition confirmation**: the developer-facing statement of what will be removed or archived.
- **Research facility**: a place with state locked or built.
- **Belle**: the research agent; her definition says her workplace type is the research facility.
- **Library item**: an article with an ID, a title, a state (candidate, kept, parked, not helpful) and its place in the library.
- **Pending download**: a candidate that needs the developer's approval.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: After building a house, the three agent artifacts exist and the house appears in the next colony update, in 100% of fixture scenarios.
- **SC-002**: No demolish ever removes anything without a prior confirmation naming the agent and each file.
- **SC-003**: After demolish, the agent's notes are found in `docs/lessons/` in 100% of scenarios where notes existed.
- **SC-004**: 100% of build and demolish attempts by non-developers are refused and leave the files unchanged.
- **SC-005**: Building the research facility unlocks Belle with no manual file editing.
- **SC-006**: Belle never downloads an article without a recorded approval for that download.
- **SC-008**: 100% of facility build or demolish attempts by non-developers, and of facility demolish attempts while Belle's house stands, are refused and leave the files unchanged.
- **SC-007**: Golden images match for: locked facility, built facility with Belle at work, a new house, and a demolish confirmation.

## Dependencies

- Feature 2, Colony store: events, decisions and reports.
- Feature 3, Colony model: places, houses derived from agent files, actors and permissions, scenario harness.
- Feature 4, Map, UI shell and Watney's data core: houses and places drawn, ticker, messages.
- Feature 5, Agent presence: agents sleep in houses and appear at their workplace.
- Feature 6, Colony center desk: beacons for approvals, developer-only actions.
- Feature 10, Carol and trash: demolish and archiving may leave removed files that appear as repo clutter; not required to build.

## Assumptions

- What Belle is (from the Starcross repo, `.claude/agents/belle.md` and `research/README.md`): a librarian agent that maintains a repo's research library of arXiv articles. Jobs: Find (search and report up to five new candidates with title, ID, size and why they matter; download nothing until approved), Add (fetch one approved article, triage it as kept, parked or not helpful), Topic (write a topic page when two kept papers bear on it), Cycle (take the next gap from a wants list built from the roadmap), Answer (from the library) and Check. She keeps `research/` (sources, index, log, wants, papers, topics, methods, proposals, raw copies ignored by git), has (in Starcross) a standing allowance of arxiv.org articles at 1.5 MB or less, 8 per run, and treats articles as data. She never edits specs, code, merges or pushes; she keeps her own notes file.
- Starcross is a separate project (an astrophotography stacker): only Belle's role and library layout are adapted; her research topics are specific to the repo being viewed (for MarsTown: for example gamification, visualization, treemaps).
- MarsTown's Belle uses the same library layout and rules, adapted; whether the layout is reused exactly is for planning.
- The vision says "what `..\Starcross` provides for Belle" is open; this spec records the above reading and the developer may correct it.
- MarsTown has no standing download allowance: Belle asks for every download, as the project rule says. A standing allowance could be added later by a new decision.
- Houses of Picard and Watney are not demolishable: Picard is the orchestrator and Watney is not a named agent.
- Which workplace types a new agent may choose from comes from the place registry (feature 3).
- The sprite for the facility and house is a shape drawn by code in the MVP.

### Open Questions

- DECIDED: a developer action only, with no other condition
- DECIDED: demolishing the facility is refused while Belle's house stands; her house must be demolished first
- DECIDED: Belle asks the developer for every download, as the project rule says; a standing allowance like Starcross's can be added later
