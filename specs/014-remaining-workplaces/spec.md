# Feature Specification: Remaining Workplaces

**Feature Branch**: not applicable (specs are not tied to a branch)

**Created**: 2026-12-16

**Status**: Draft

**Input**: User description: "Places for Scrooge, Xavier and Wright's other work."

**Feature number**: 14 (see the vision, `docs/MarsTown_Vision.md`)

## Dependencies

- Feature 3, Colony model: the place registry and the map-object kinds.
- Feature 4, Map, UI shell and Watney's data core: drawing places on the map.
- Feature 5, Agent presence: reports, standing at a workplace, expiry back home.
- Feature 6, Colony center desk: beacons, where Xavier's suggestions show.
- Feature 8, Farm and sols: Wright's code quality work already has a place, the farm.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - See Scrooge, Xavier and Wright at work (Priority: P1)

The developer sees where Scrooge (audits specs and roadmap), Xavier (reviews agents and suggests improvements) and Wright (architecture and refactor work beyond the farm) work. Each has a place on the map; Wright has two, the farm and an architecture place. When one reports starting work, the agent stands at that place, and goes home to sleep when its report expires.

**Why this priority**: These agents have no place today; without one they cannot be shown at work.

**Independent Test**: Fixture repo with the three agent definitions, an event script of start reports, and the expected colony JSON.

**Acceptance Scenarios**:

1. **Given** an idle Scrooge, **When** Scrooge reports starting an audit, **Then** the colony JSON puts Scrooge at his workplace and the scene shows him there.
2. **Given** Scrooge at his workplace, **When** his report expires with no new report, **Then** he is at his house, asleep.
3. **Given** Xavier reports starting a review, **When** the colony is derived, **Then** Xavier is at his workplace.
4. **Given** Wright's definition lists two place types (farm and architecture place), **When** Wright reports refactor work naming the architecture place, **Then** he is at the architecture place; **When** he reports code quality work naming the farm, **Then** he is at the farm.
5. **Given** a report that names a place type not listed in the agent's `Workplace:` line, **When** the colony is derived, **Then** the agent stays at its house and the colony JSON notes the mismatch as data, with no error.
6. **Given** the scene with all three agents at work, **When** rendered, **Then** it matches the approved golden image.

---

### User Story 2 - Findings and suggestions are visible (Priority: P2)

The developer can see Scrooge's findings and Xavier's suggestions without reading files. Xavier's suggestions appear as beacons at the colony center. DECIDED: Scrooge's findings show at his place always, and as a beacon at the colony center desk only when a finding needs the developer's decision.

**Why this priority**: The agents only help if their output is seen.

**Independent Test**: Fixture repo with recorded suggestions and findings; expected colony JSON lists the beacons.

**Acceptance Scenarios**:

1. **Given** Xavier has recorded 2 suggestions, **When** the colony is derived, **Then** the colony center shows 2 Xavier beacons.
2. **Given** the developer has dealt with a suggestion, **When** the colony is derived, **Then** that beacon is gone.
3. **Given** Scrooge has recorded a finding that needs no decision, **When** the colony is derived, **Then** the finding is shown at Scrooge's place and no beacon appears at the desk.
4. **Given** Scrooge has recorded a finding that needs the developer's decision, **When** the colony is derived, **Then** the finding is shown at his place and one Scrooge beacon, labeled, appears at the colony center desk.
5. **Given** the developer has dealt with that finding, **When** the colony is derived, **Then** its beacon is gone and the finding stays at his place as dealt with.

---

### User Story 3 - Unknown workplace falls back safely (Priority: P3)

An agent whose definition names a workplace type the game does not know stays at its house, with no error.

**Why this priority**: A new agent kind must never break the map.

**Independent Test**: Fixture agent with a made-up workplace type.

**Acceptance Scenarios**:

1. **Given** an agent whose workplace type is unknown, **When** it reports starting work, **Then** it stays at its house and the colony JSON notes the unknown type as data, with no error.
2. **Given** the place registry, **When** it is listed, **Then** it includes the new places for Scrooge, Xavier and Wright's other work beside the existing ones.

---

### User Story 4 - Scrooge runs the status sync (Priority: P3)

Scrooge can run the status sync (specs 002 and 003) as part of his consistency checks. The game also runs it itself, so nothing depends on Scrooge.

**Why this priority**: The sync is a fixed script that Scrooge may call; the game already covers it.

**Independent Test**: Fixture repo where a spec file's status line differs from the stored copy; run the sync as Scrooge and as the game.

**Acceptance Scenarios**:

1. **Given** a spec whose status line differs from the stored copy, **When** Scrooge runs the sync, **Then** the difference is recorded and, if it was not made by the developer, it is flagged.
2. **Given** the same fixture and Scrooge never runs the sync, **When** the game opens or Start new day runs, **Then** the same difference is recorded and flagged, so the result does not depend on Scrooge.
3. **Given** the sync runs, **When** it finishes, **Then** no AI was used and no spec file was changed.

---

### Edge Cases

- Two agents share one place (if Scrooge and Xavier share a building): both are shown, neither hides the other.
- An agent reports at a place whose kind is not built yet: it stays home as in Story 3.
- Wright reports with no place type: shown at the farm, his existing place, unless the report names another.
- Report text from agents is shown as data, never as instructions.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The place registry MUST include a workplace type for Scrooge, one for Xavier, and one for Wright's work beyond the farm. Whether Scrooge and Xavier share a type is an assumption below.
- **FR-002**: Each agent definition's `Workplace:` line MAY list several place types (Wright: farm and architecture place). A report MUST name which place type it is for; that type MUST resolve to a place in the registry, and the agent MUST stand there while its report is current.
- **FR-003**: An agent MUST return to its house and sleep when its report expires.
- **FR-004**: An agent whose workplace type is unknown MUST stay at its house without an error, and the unknown type MUST be listed in the colony data.
- **FR-005**: Xavier's recorded suggestions MUST appear as beacons at the colony center and MUST disappear when dealt with.
- **FR-006**: Scrooge's recorded findings MUST be visible at his place on the map at all times. A finding that needs the developer's decision MUST also show as a beacon at the colony center desk, and only such a finding does; the beacon MUST disappear when the finding is dealt with.
- **FR-007**: Wright's code quality work MUST still be at the farm; only his other work uses the new place.
- **FR-008**: Scrooge MUST be able to run the status sync (specs 002 and 003) as part of his consistency checks. The game also runs it when it opens and at Start new day, so correctness does not depend on Scrooge running it. The sync is a fixed script with no AI; it records any spec whose status line differs from the stored copy, and flags changes not made by the developer.
- **FR-009**: Each new place MUST be a labeled shape in the MVP, drawn by code, with a label that does not depend on color alone.
- **FR-010**: Every scenario MUST be checkable as a scenario-harness test (fixture repo, event script, expected colony JSON) and as a golden-image check.
- **FR-011**: Reading or showing these places MUST NOT change data; developer-only actions are unaffected.

### Key Entities

- **Workplace type**: A kind of place an agent definition names; a definition may name several (for example Wright: farm and architecture place), and each report names which one it is for.
- **Place**: A map location of a workplace type, listed in the place registry.
- **Beacon**: A marker at the colony center for something waiting on the developer, such as a Xavier suggestion or a Scrooge finding that needs a decision.
- **Finding**: A recorded note from Scrooge about an inconsistency in the specs or roadmap.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: In the fixture, each of Scrooge, Xavier and Wright is shown at its workplace while its report is current and at home after expiry, in 100 percent of scripted cases.
- **SC-002**: The place registry lists every place named by every agent definition in the fixture, or reports the unknown ones as data.
- **SC-003**: An unknown workplace type causes zero errors across the fixture cases.
- **SC-004**: The developer can tell which beacon count at the colony center belongs to Xavier at a glance, by label and not color alone.
- **SC-005**: The scene golden images for the new places match the approved ones.

## Assumptions

- The exact look of the new places is left to the style guide; the MVP uses labeled shapes, and the final look follows the style guide.
- Scrooge and Xavier are assumed to have separate places in the MVP; sharing one building is an open choice the developer may make.
- Wright's work beyond the farm is assumed to happen at one new place for architecture work; where it is on the map is left to the plan.
- Findings and suggestions are recorded in the shared database or files in the repo; the game keeps no private state.
- Presence, expiry and beacons are those of features 5 and 6; this feature adds places, not new rules for them.
- The UI technology is chosen in feature 4 and its plan; nothing here depends on it.
