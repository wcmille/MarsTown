# Feature Specification: Remaining Workplaces

**Feature Directory**: `specs/014-remaining-workplaces`

**Created**: 2026-12-16

**Status**: In progress (2026-12-16); built T001-T020; owed: T021 mockup, then T022-T046

**Input**: User description: "Places for Scrooge, Xavier and Wright's other work."

**Feature number**: 14 (see the vision, `docs/MarsTown_Vision.md`)

**Scope (re-scoped 2026-12-16)**: this feature was written before 002 to 006, 008 to 010 and 012 were built. Much of what it asked for now exists. The three place types are in the registry, the agents' `Workplace:` entries are in `docs/Agent_Workplaces.md`, the store takes the `suggestion`, `finding` and `resolved` kinds, presence stands an agent at any registry place and sends it home at expiry, and the desk has a beacon registry. This feature no longer builds any store code, any presence or fallback rule, any new drawing path or any desk mechanism. It builds one small headless library, `MarsTown.Workplaces` (open suggestions and findings from events, a colony-JSON contributor for `places[].findings`, and two beacon kinds, as `MarsTown.Aliens` and `MarsTown.Carol` did), characterization scenarios for what is built, and one drawing slice in `MarsTown.Scene` and `MarsTown.Game`. The audit with evidence is in [research.md](research.md) R0. The split is: tasks T001-T019 build now with no developer input; T020-T036 draw and wire the UI and stop at a new mockup and at each golden image; T037-T039 are polish. Nothing in this feature waits for a Draft spec (007, 011, 013); see "Dependencies". Developer decision folded in 2026-12-16: Wright is at the farm whenever he is working, so the audit office and the review office are the only new drawn places (the architecture place is an open decision, research D11).

## Dependencies

All built (Done or built far enough, evidence in research.md R0):

- Feature 2, Colony store: template v2 kinds `suggestion`, `finding`, `resolved` (T037-T057 all built).
- Feature 3, Colony model: the place registry (`audit-office`, `review-office`, `architecture-place`), `Workplace:` parsing, the warnings `place-type-not-listed` and `workplace-unknown-type`, the contributor hook.
- Feature 4, Map, UI shell and Watney's data core: `MarsTown.Scene` and the golden-image tests.
- Feature 5, Agent presence: reports, standing at a workplace, expiry back home.
- Feature 6, Colony center desk: the beacon registry (`IBeaconKind`, `BeaconRegistry`), the desk panel.
- Feature 8, Farm and sols: Wright's code quality work already has a place, the farm (`farm` in the registry, `FarmLayer` in the scene).

Patterns followed, not depended on: 009 (library, contributor, scene slice, golden candidates), 010 (library, contributor, beacon kind registered in the game, mockup gate), 012 (extend `MarsTown.Scene`).

Not dependencies: 007 Watney acts, 011 Research facility, houses and Belle, 013 Time-lapse. All three are Draft, and nothing here reads or writes what they own. Soft touch points, for whoever builds them later: 011 will also need map tiles (its slots must not overlap the three places, tile test in T021), and 013's snapshots may want `places[].findings`.

## User Scenarios & Testing *(mandatory)*

Every scenario is checkable as a scenario-harness test (fixture repo, event script, expected colony JSON), a scene test on primitives, or a golden-image check. Scenarios that the earlier features already pass are listed under "Already built" and become characterization tests (a test that passes at once is proven by breaking the code on purpose, seeing it fail, and reverting).

### User Story 1 - See Scrooge, Xavier and Wright at work (Priority: P1)

The developer sees where Scrooge (audits specs and roadmap) and Xavier (reviews agents and suggests improvements) work, and that Wright works at the farm. Scrooge and Xavier each get a place on the map. DECIDED (developer, 2026-12-16): Wright is at the farm whenever he is working, refactors and surveys alike. The `architecture-place` that this spec first gave Wright for "work beyond the farm" is therefore no longer assumed to be needed; whether it is kept, and for what, is an open decision (research D11). Until the developer decides, no task here draws it. When one of the agents reports starting work, it stands at its place, and goes home to sleep when its report expires.

**Why this priority**: These agents have no place on the map today; without one they cannot be shown at work.

**Independent Test**: Fixture repo with the agent definitions, an event script of start reports, and the expected colony JSON.

**Already built**: the three place types are in the registry (003 `PlaceTypes`, `RegistryTests`); `docs/Agent_Workplaces.md` gives scrooge `audit-office`, xavier `review-office`, wright `farm, architecture-place`; the colony JSON puts Wright at `architecture-place` when he reports it (`us2-wright.scenario.json`, `ReservedNamesTests`; those tests stay green only if D11 keeps the type or they are updated with it); presence resolves any registry type to a place id and handles expiry, walking and sleeping (005 `ColonyPlaceDirectory`, `PresenceRules`, `ArrivalScenarios`); the not-listed fallback warns with `place-type-not-listed` (003 `PlaceResolver`). **Partly built**: Scrooge and Xavier have no scenario of their own; no scenario pins that a Wright report naming `farm` still gives the farm. **Not built**: any drawing of the audit and review offices (the scene draws a figure at a place that is not a construction site at its house, `SceneBuilder.Presence.cs`), the labels, and the golden image.

**Acceptance Scenarios**:

1. **Given** an idle Scrooge, **When** Scrooge reports starting an audit, **Then** the colony JSON puts Scrooge at `audit-office` and the scene shows him there.
2. **Given** Scrooge at his workplace, **When** his report expires with no new report, **Then** he is at his house, asleep.
3. **Given** Xavier reports starting a review, **When** the colony is derived, **Then** Xavier is at `review-office`.
4. **Given** Wright reports refactor work, **When** the colony is derived, **Then** he is at the farm; **When** he reports a survey or code quality work, **Then** he is also at the farm. (Today `docs/Agent_Workplaces.md` lists `wright: farm, architecture-place`, so a report that names no place type gives the "report names none" note and leaves him at his house; see FR-007 and research D11 for the change this needs.)
5. **Given** a report that names a place type not listed for the agent, **When** the colony is derived, **Then** the agent stays at its house and the colony JSON carries the warning `place-type-not-listed` as data, with no error.
6. **Given** the scene with all three agents at work, **When** rendered, **Then** it matches the approved golden image.

---

### User Story 2 - Findings and suggestions are visible (Priority: P2)

The developer can see Scrooge's findings and Xavier's suggestions without reading files. Xavier's suggestions appear as beacons at the colony center. DECIDED: Scrooge's findings show at his place always, and as a beacon at the colony center desk only when a finding needs the developer's decision.

**Why this priority**: The agents only help if their output is seen.

**Independent Test**: Fixture repo with recorded suggestion, finding and resolved events; expected colony JSON lists the beacons and the place findings.

**Already built**: the three kinds are accepted, checked and documented by the store (002 `DetailRules`, `RecordKindTests`, `DocumentationV2Tests`, `docs/colony-report-template.md`); the presence views skip `resolved`; the desk has `IBeaconKind`, `BeaconRegistry`, the `desk.beacons[]` JSON and a panel that draws any kind's beacon with a fallback square and a short label (006). **Not built**: reading open items from events, the two beacon kinds, `places[].findings`, the placing of findings at Scrooge's place, any registration in the game.

**Acceptance Scenarios**:

1. **Given** Xavier has recorded 2 suggestions, **When** the colony is derived, **Then** the colony center shows 2 Xavier beacons.
2. **Given** the developer has dealt with a suggestion, **When** the colony is derived, **Then** that beacon is gone.
3. **Given** Scrooge has recorded a finding that needs no decision, **When** the colony is derived, **Then** the finding is shown at Scrooge's place and no beacon appears at the desk.
4. **Given** Scrooge has recorded a finding that needs the developer's decision, **When** the colony is derived, **Then** the finding is shown at his place and one Scrooge beacon, labeled, appears at the colony center desk.

---

### User Story 3 - Unknown workplace falls back safely (Priority: P3)

An agent whose definition names a workplace type the game does not know stays at its house, with no error.

**Why this priority**: A new agent kind must never break the map.

**Independent Test**: Fixture agent with a made-up workplace type.

**Already built**: `workplace-unknown-type` for a `Workplace:` type outside the registry (003 `ColonyDeriver`); `ColonyPlaceDirectory` returns null for a type outside the registry and presence leaves the agent at its house with a note (005). The new registry types are listed (`RegistryTests`). **Not built**: a scenario with this feature's fixtures.

**Acceptance Scenarios**:

1. **Given** an agent whose workplace type is unknown, **When** it reports starting work, **Then** it stays at its house and the colony JSON notes the unknown type as data (`workplace-unknown-type`), with no error.
2. **Given** the place registry, **When** it is listed, **Then** it includes the places for Scrooge, Xavier and Wright's other work beside the existing ones.

---

The status sync is owned by features 2 and 3; Scrooge may run it as part of his checks (cross-reference only, nothing here changes it).

### Edge Cases

- An agent reports at a place whose kind is not built yet: it stays home as in Story 3.
- Report text from agents is shown as data, never as instructions.
- A `resolved` event that names no open item is stored and ignored; a repeated `id` from one agent is one item; resolving a finding that needs a decision clears both the list entry and the beacon.
- Two agents at one place: no rule here; 005's overlap rule applies.
- A colony with none of the three agents draws none of the three places (so no approved golden image of an earlier feature changes, FR-010).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The place registry MUST include a workplace type for Scrooge and one for Xavier. It also holds `architecture-place` (built by 003); whether that stays is research D11. Built (003); a test keeps it so.
- **FR-002**: Each agent entry's place list MAY name several place types. A report MUST name which place type it is for when the entry lists more than one; that type MUST resolve to a place in the registry, and the agent MUST stand there while its report is current. Built (003, 005); characterization tests.
- **FR-003**: An agent MUST return to its house and sleep when its report expires. Built (005); characterization test.
- **FR-004**: An agent whose workplace type is unknown MUST stay at its house without an error, and the unknown type MUST be listed in the colony data. Built (003, 005); characterization test.
- **FR-005**: Xavier's recorded suggestions MUST appear as beacons at the colony center and MUST disappear when dealt with.
- **FR-006**: Scrooge's recorded findings MUST be visible at his place on the map at all times. A finding that needs the developer's decision MUST also show as a beacon at the colony center desk, and only such a finding does; the beacon MUST disappear when the finding is dealt with.
- **FR-007**: Wright MUST be at the farm whenever he is working (developer decision, 2026-12-16). With `wright: farm, architecture-place` in `docs/Agent_Workplaces.md` this holds only when his reports name `farm`; the entry is changed to `wright: farm` only when the developer decides D11 (that file is a doc, not an agent definition). Until then a test pins the current behavior.
- **FR-008**: Each new place (the audit office and the review office) MUST be a labeled shape in the MVP, drawn by code in `MarsTown.Scene`, with a label and an outline that do not depend on color alone. The look follows an approved mockup (a new one; none of the approved boards shows these places).
- **FR-009**: Every scenario MUST be checkable as a scenario-harness test (fixture repo, event script, expected colony JSON) and, where it is drawn, as a golden-image check.
- **FR-010**: A place MUST be drawn only when a known agent lists its type; a colony without Scrooge, Xavier and Wright draws exactly what it draws today, so no approved golden image of another feature changes except where a fixture already contains one of the three agents (those images go to candidates for the developer's approval).
- **FR-011**: The open suggestions and findings MUST be derived from events only; the game keeps no private state.

### Key Entities

- **Workplace type**: A kind of place an agent entry names; an entry may name several, and each report names which one it is for.
- **Place**: A map location of a workplace type, listed in the place registry.
- **Beacon**: A marker at the colony center for something waiting on the developer, such as a Xavier suggestion or a Scrooge finding that needs a decision.
- **Finding**: A recorded note from Scrooge about an inconsistency in the specs or roadmap.
- **Suggestion**: A recorded note from Xavier about an improvement to the agents.
- **Open item**: A suggestion or finding with no later `resolved` event naming it.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: In the fixture, each of Scrooge, Xavier and Wright is shown at its workplace while its report is current and at home after expiry, in 100 percent of scripted cases.
- **SC-002**: The place registry lists every place named by every agent entry in the fixture, or reports the unknown ones as data.
- **SC-003**: An unknown workplace type causes zero errors across the fixture cases.
- **SC-004**: The developer can tell which beacon belongs to Xavier and which to Scrooge at a glance, by label and not color alone (a test that the label text names the agent and the count).
- **SC-005**: The scene golden images for the new places match the approved ones, and no other approved golden image changes without the developer's approval of its candidate.

## Assumptions

- The exact look of the new places is left to the new mockup and then the style guide; the MVP uses labeled shapes (rectangle, hexagon, trapezoid) drawn by code.
- Scrooge and Xavier have separate places in the MVP; sharing one building is an open choice the developer may make (research R1).
- Wright works at the farm (decided). The `architecture-place` registry type stays in the registry (built, tested) and is not drawn by this feature unless the developer decides otherwise (research D11); if kept it would be labeled ARCHITECTURE OFFICE.
- Findings and suggestions are events in the colony store (template v2, built); the game keeps no private state.
- Presence, expiry, fallbacks and the beacon mechanism are those of features 3, 5 and 6; this feature adds places, two beacon kinds and a findings list, not new rules.
- Who emits `suggestion` and `finding` reports is a matter for the agents' definitions (`.claude/agents/`, which no agent edits) and `docs/Agent_Project.md`; the developer decides (research D9).
- The UI technology is chosen in feature 4 and its plan; nothing here depends on it.

## History

- 2026-12-16: written Draft. Re-scoped the same day against 002 to 006, 008 to 010 and 012 (research R0); status set to Planned on the instruction of the developer's session; Wright-at-the-farm decision folded in. The old "T003 gate" (014 waits for 002 T037-T054) is satisfied: all of 002 T037-T057 are built and 002 is Done.
- 2026-12-16: In progress. Built T001-T020: characterization scenarios for Scrooge, Xavier, Wright and several Wrights (no gap found), the library `MarsTown.Workplaces` (open items, `places[].findings`, the `xavier-suggestion` and `scrooge-finding` beacon kinds, not yet registered in the game) and the report lines in `docs/Agent_Project.md`. 006's `IBeaconKind` gained `LabelFor` (default: the fixed label). New decision D14 (findings while Scrooge is home). Stopped at the T021 mockup gate.
