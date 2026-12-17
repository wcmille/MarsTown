# Feature Specification: Remaining Workplaces

**Feature Directory**: `specs/014-remaining-workplaces`

**Created**: 2026-12-16

**Status**: Done (2026-12-16): built; accepted by the developer 2026-12-16; amendment A1 (findings and suggestions are beacons over the offices) built with 006; the manual run T041 and the style guide T044 done; still open as decisions, not tasks: D9, D15, D16 (research.md)

**Amendment 2026-12-16 (developer)**: "Xavier suggestions should appear on Xavier's office. Scrooge also has an office, that's where his findings should go. Questions can appear at Watney's location. I think that means we get rid of the desk." and "Clicking on them is where we initiate action." Xavier's suggestions float as a beacon over the review office and ALL of Scrooge's open findings as a beacon over the audit office, drawn by spec 006's amendment (beacons on the map; the desk screen goes away); a click opens the list and the confirmation. The findings tag on a feature's building and the routing of findings to the building of their feature (T030, T031, T052, T054) are superseded; Scrooge himself still stands at the building of the feature he audits (US1 scenarios 7 to 11, FR-012, T047 to T050, T053). See "Amendment A1" at the end. Lines below marked SUPERSEDED read as the amendment says.

**Input**: User description: "Places for Scrooge, Xavier and Wright's other work."

**Feature number**: 14 (see the vision, `docs/MarsTown_Vision.md`)

**Scope (re-scoped 2026-12-16)**: this feature was written before 002 to 006, 008 to 010 and 012 were built. Much of what it asked for now exists. The three place types are in the registry, the agents' `Workplace:` entries are in `docs/Agent_Workplaces.md`, the store takes the `suggestion`, `finding` and `resolved` kinds, presence stands an agent at any registry place and sends it home at expiry, and the desk has a beacon registry. This feature no longer builds any store code, any presence or fallback rule, any new drawing path or any desk mechanism. It builds one small headless library, `MarsTown.Workplaces` (open suggestions and findings from events, a colony-JSON contributor for `places[].findings`, and two beacon kinds, as `MarsTown.Aliens` and `MarsTown.Carol` did), characterization scenarios for what is built, and one drawing slice in `MarsTown.Scene` and `MarsTown.Game`. The audit with evidence is in [research.md](research.md) R0. The split is: tasks T001-T019 build now with no developer input; T020-T036 draw and wire the UI and stop at a new mockup and at each golden image; T037-T039 are polish. Nothing in this feature waits for a Draft spec (007, 011, 013); see "Dependencies". Developer decision folded in 2026-12-16: Wright is at the farm whenever he is working, so the audit office and the review office are the only new drawn places (the architecture place is an open decision, research D11). Developer decision folded in 2026-12-16 (second): Scrooge mostly audits documents that belong to a feature, so he stands at that feature's building on the map, as Hodor does; the audit office is only the fallback (research R14). This adds a small place-resolution rule in 003 and 005 (tasks T047-T052), a feature on each open item, and findings that show at the building of their feature.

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

The developer sees where Scrooge (audits specs and roadmap) and Xavier (reviews agents and suggests improvements) work, and that Wright works at the farm. Xavier gets a place on the map (the review office). Scrooge stands at the building of the feature he is auditing, exactly where the developer would look for the feature (DECIDED, developer, 2026-12-16: "Scrooge can go to an office if there is nowhere else to go, but generally Scrooge is going to be auditing documents that are associated with a feature, and he should just go to that building's location on the map"); the audit office is where he goes when his report names no feature, or the feature has no building. DECIDED (developer, 2026-12-16): Wright is at the farm whenever he is working, refactors and surveys alike. The `architecture-place` that this spec first gave Wright for "work beyond the farm" is therefore no longer assumed to be needed; whether it is kept, and for what, is an open decision (research D11). Until the developer decides, no task here draws it. When one of the agents reports starting work, it stands at its place, and goes home to sleep when its report expires.

**Why this priority**: These agents have no place on the map today; without one they cannot be shown at work.

**Independent Test**: Fixture repo with the agent definitions, an event script of start reports, and the expected colony JSON.

**Already built**: the three place types are in the registry (003 `PlaceTypes`, `RegistryTests`); `docs/Agent_Workplaces.md` gives scrooge `audit-office`, xavier `review-office`, wright `farm, architecture-place`; the colony JSON puts Wright at `architecture-place` when he reports it (`us2-wright.scenario.json`, `ReservedNamesTests`; those tests stay green only if D11 keeps the type or they are updated with it); presence resolves any registry type to a place id and handles expiry, walking and sleeping (005 `ColonyPlaceDirectory`, `PresenceRules`, `ArrivalScenarios`); the not-listed fallback warns with `place-type-not-listed` (003 `PlaceResolver`). **Partly built**: Scrooge and Xavier have no scenario of their own; no scenario pins that a Wright report naming `farm` still gives the farm. **Not built**: any drawing of the audit and review offices (the scene draws a figure at a place that is not a construction site at its house, `SceneBuilder.Presence.cs`), the labels, and the golden image; and the rule that puts Scrooge at a feature's building (today `PlaceResolver` in 003 and `ColonyPlaceDirectory` in 005 give the audit office whatever feature the report names). The scene needs nothing new for a figure at a building: a presence row at `construction-site:<feature>` already stands at `BuildingSpot`.

**Acceptance Scenarios**:

1. **Given** an idle Scrooge, **When** Scrooge reports starting an audit that names no feature, **Then** the colony JSON puts Scrooge at `audit-office` and the scene shows him there (the fallback). When the report names a feature that has a building, see scenario 7.
2. **Given** Scrooge at his workplace, **When** his report expires with no new report, **Then** he is at his house, asleep.
3. **Given** Xavier reports starting a review, **When** the colony is derived, **Then** Xavier is at `review-office`.
4. **Given** Wright reports refactor work, **When** the colony is derived, **Then** he is at the farm; **When** he reports a survey or code quality work, **Then** he is also at the farm. (Today `docs/Agent_Workplaces.md` lists `wright: farm, architecture-place`, so a report that names no place type gives the "report names none" note and leaves him at his house; see FR-007 and research D11 for the change this needs.)
5. **Given** a report that names a place type not listed for the agent, **When** the colony is derived, **Then** the agent stays at its house and the colony JSON carries the warning `place-type-not-listed` as data, with no error.
6. **Given** the scene with all three agents at work, **When** rendered, **Then** it matches the approved golden image.
7. **Given** Scrooge reports starting an audit with `feature` naming a feature that has a building (by folder name or by number, as Hodor's reports do), **When** the colony is derived, **Then** Scrooge's place is that feature's building (`construction-site:<feature>`, the same place id Hodor's would be), the presence row is working there, and the scene shows him at the building's spot, not at the audit office.
8. **Given** Scrooge reports with no `feature`, or a `feature` that names no spec, **When** the colony is derived, **Then** he is at `audit-office`; for a feature that names no spec the colony JSON also carries the warning `place-feature-missing` as data and the presence row a note, with no error.
9. **Given** Scrooge audits in two worktrees, one report naming feature A and one naming feature B, **When** the colony is derived, **Then** there are two Scrooge rows, each at its own feature's building, ordered by worktree path and labeled `Scrooge (<branch>)` as several Hodors are; a worktree whose report names no feature has its row at the audit office.
10. **Given** Scrooge at a feature's building whose report then expires, **When** time passes, **Then** he walks from the building to his house and sleeps, as Hodor does.
11. **Given** Xavier reports starting a review naming any feature, **When** the colony is derived, **Then** Xavier is still at `review-office` (his rule is unchanged; research D15 asks whether it should change).

---

### User Story 2 - Findings and suggestions are visible (Priority: P2)

The developer can see Scrooge's findings and Xavier's suggestions without reading files. Xavier's suggestions appear as beacons at the colony center. DECIDED: Scrooge's findings show at the place they belong to always (the building of the feature the finding names, else the audit office), and as a beacon at the colony center desk only when a finding needs the developer's decision. (SUPERSEDED 2026-12-16 by A1: Xavier's beacon floats over the review office, all of Scrooge's findings are one beacon over the audit office, and there is no desk screen.)

**Why this priority**: The agents only help if their output is seen.

**Independent Test**: Fixture repo with recorded suggestion, finding and resolved events; expected colony JSON lists the beacons and the place findings.

**Already built**: the three kinds are accepted, checked and documented by the store (002 `DetailRules`, `RecordKindTests`, `DocumentationV2Tests`, `docs/colony-report-template.md`); the presence views skip `resolved`; the desk has `IBeaconKind`, `BeaconRegistry`, the `desk.beacons[]` JSON and a panel that draws any kind's beacon with a fallback square and a short label (006). **Not built**: reading open items from events, the two beacon kinds, `places[].findings`, the placing of findings at Scrooge's place, any registration in the game.

**Acceptance Scenarios**:

1. **Given** Xavier has recorded 2 suggestions, **When** the colony is derived, **Then** the colony center shows 2 Xavier beacons.
2. **Given** the developer has dealt with a suggestion, **When** the colony is derived, **Then** that beacon is gone.
3. (SUPERSEDED, A1) **Given** Scrooge has recorded a finding that needs no decision, **When** the colony is derived, **Then** the finding is shown at its place (see scenarios 5 and 6) and no beacon appears at the desk. Now: it counts in the beacon over the audit office.
4. **Given** Scrooge has recorded a finding that needs the developer's decision, **When** the colony is derived, **Then** the finding is shown at its place and one Scrooge beacon, labeled, appears at the colony center desk.
5. (SUPERSEDED, A1: all findings are listed at the audit office) **Given** a finding whose report names a feature that has a building, **When** the colony is derived, **Then** the finding is listed in `places[].findings` of that building's place (`construction-site:<feature>`) and the scene tags that building with the findings count; a finding that names no feature, or a feature with no building, is listed at `audit-office`.
6. (SUPERSEDED, A1) **Given** findings for two features and one for none, **When** the colony is derived, **Then** each place lists only its own findings, in event order, and a `resolved` removes the finding from whichever place lists it.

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
- Two agents at one place: no rule here; 005's overlap rule applies. Hodor and Scrooge at one feature's building is the common case, so the figures and labels follow 005's rule (Hodor stands there for building, Scrooge for auditing; the labels tell them apart).
- A feature named that has no building (the feature does not exist in `specs/`, a misspelling, or a spec folder not made yet): Scrooge is at the audit office, the warning `place-feature-missing` is data, the presence row carries a fixed-text note, never an error. The same report text is never used as a path or id beyond matching it against the known feature folders.
- A feature that exists but whose building is not drawn yet: the scene draws a building for every feature in the colony (a Draft spec as a hologram, 012), so the building is there; if a future change draws none, the figure falls back to the audit office through the same rule.
- Scrooge auditing several features across worktrees: one row per worktree, each at its own feature's building (scenario 9); a single Scrooge in one worktree who moves from feature A to B with a new report is at B from that report, with the walk from A to B as for Hodor (005's rule for a changed place).
- (SUPERSEDED, A1: every finding is at the audit office) Findings per feature building versus per office: a finding belongs to the place of the feature in its own report (not to where Scrooge stands now); it stays on that place until resolved. A finding that names a feature with no building is listed at the audit office, and the office tag counts it.
- A colony with Scrooge but no feature named in any report draws the audit office as today's plan says (empty, labeled); the audit office stays on the map while a known agent lists its type, with or without a figure.
- A colony with none of the three agents draws none of the three places (so no approved golden image of an earlier feature changes, FR-010).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The place registry MUST include a workplace type for Scrooge and one for Xavier. It also holds `architecture-place` (built by 003); whether that stays is research D11. Built (003); a test keeps it so.
- **FR-002**: Each agent entry's place list MAY name several place types. A report MUST name which place type it is for when the entry lists more than one; that type MUST resolve to a place in the registry, and the agent MUST stand there while its report is current. Built (003, 005); characterization tests.
- **FR-003**: An agent MUST return to its house and sleep when its report expires. Built (005); characterization test.
- **FR-004**: An agent whose workplace type is unknown MUST stay at its house without an error, and the unknown type MUST be listed in the colony data. Built (003, 005); characterization test.
- **FR-005**: (amended, A1: over the review office) Xavier's recorded suggestions MUST appear as beacons at the colony center and MUST disappear when dealt with.
- **FR-006**: (SUPERSEDED, A1-FR-015 to FR-017) Scrooge's recorded findings MUST be visible on the map at all times, at the building of the feature each finding names, or at the audit office when it names none or its feature has no building (FR-013). A finding that needs the developer's decision MUST also show as a beacon at the colony center desk, and only such a finding does; the beacon MUST disappear when the finding is dealt with.
- **FR-007**: Wright MUST be at the farm whenever he is working (developer decision, 2026-12-16), standing on a farm tile, on the plots; several Wrights are on different tiles by a fixed rule (research R13) and nothing is capped. With `wright: farm, architecture-place` in `docs/Agent_Workplaces.md` this holds only when his reports name `farm`; the entry is changed to `wright: farm` only when the developer decides D11 (that file is a doc, not an agent definition). Until then a test pins the current behavior.
- **FR-008**: Each new place (the audit office, the fallback place for Scrooge, and the review office) MUST be a labeled shape in the MVP, drawn by code in `MarsTown.Scene`, with a label and an outline that do not depend on color alone. The look follows an approved mockup (a new one; none of the approved boards shows these places).
- **FR-009**: Every scenario MUST be checkable as a scenario-harness test (fixture repo, event script, expected colony JSON) and, where it is drawn, as a golden-image check.
- **FR-010**: A place MUST be drawn only when a known agent lists its type; a colony without Scrooge, Xavier and Wright draws exactly what it draws today, so no approved golden image of another feature changes except where a fixture already contains one of the three agents (those images go to candidates for the developer's approval).
- **FR-011**: The open suggestions and findings MUST be derived from events only; the game keeps no private state.
- **FR-012**: When Scrooge's report names a feature that has a building, Scrooge's place MUST be that building (`construction-site:<feature>`, found by folder name or number as Hodor's is); otherwise it MUST be `audit-office`. The rule holds in 003's `agents[].place` and in 005's presence row alike, with the walk from and to that place, and expiry sends him home as for any agent. A feature that names no spec gives the audit office, the warning `place-feature-missing` as data, and no error. Xavier's rule is unchanged (research D15).
- **FR-013**: (SUPERSEDED, A1-FR-016) Each open finding MUST be listed in `places[].findings` of the place of the feature in its own report when that is a building, and of `audit-office` otherwise; the scene MUST draw the findings tag on the place that lists them (the building, or the audit office), with the count and a "!" and the word "decision" for each finding that needs one, not by color alone.
- **FR-014**: The audit office MUST be drawn whenever a known agent lists its type, as the fallback place, and MUST be labeled so on the mockup and in the style guide (research D14).

### Key Entities

- **Workplace type**: A kind of place an agent entry names; an entry may name several, and each report names which one it is for.
- **Place**: A map location of a workplace type, listed in the place registry, or a feature's building.
- **Feature building**: the building of a feature that has a spec, the place `construction-site:<feature>`. Hodor stands there to build; Scrooge stands there to audit its documents (FR-012). It is a place that two agents can share.
- **Beacon**: A marker at the colony center for something waiting on the developer, such as a Xavier suggestion or a Scrooge finding that needs a decision.
- **Finding**: A recorded note from Scrooge about an inconsistency in the specs or roadmap.
- **Suggestion**: A recorded note from Xavier about an improvement to the agents.
- **Open item**: A suggestion or finding with no later `resolved` event naming it.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: In the fixture, each of Scrooge, Xavier and Wright is shown at its workplace while its report is current and at home after expiry, in 100 percent of scripted cases; Scrooge's workplace is the building of the feature his report names, else the audit office.
- **SC-002**: The place registry lists every place named by every agent entry in the fixture, or reports the unknown ones as data.
- **SC-003**: An unknown workplace type causes zero errors across the fixture cases.
- **SC-004**: The developer can tell which beacon belongs to Xavier and which to Scrooge at a glance, by label and not color alone (a test that the label text names the agent and the count).
- **SC-005**: The scene golden images for the new places match the approved ones, and no other approved golden image changes without the developer's approval of its candidate.

## Assumptions

- The exact look of the new places is left to the new mockup and then the style guide; the MVP uses labeled shapes (rectangle, hexagon, trapezoid) drawn by code.
- Scrooge and Xavier have separate places in the MVP (the audit office, only the fallback for Scrooge, and the review office); sharing one building is an open choice the developer may make (research R1). The audit office is small in the story: most of the time Scrooge is at a feature's building.
- Scrooge's `Workplace:` entry stays `audit-office` (no new registry type): the type names his default place, and a feature in the report moves him to that feature's building (research R14).
- The farm square may be extended up and left and down and left, up to the same down-and-left distance as the buildings (developer decision 2026-12-16; style guide "Growth directions", spec 008 plan). Wrights stand on any farm tile, on the plots, so nothing here depends on its size.
- Wright works at the farm (decided). The `architecture-place` registry type stays in the registry (built, tested) and is not drawn by this feature unless the developer decides otherwise (research D11); if kept it would be labeled ARCHITECTURE OFFICE.
- Findings and suggestions are events in the colony store (template v2, built); the game keeps no private state.
- Presence, expiry, fallbacks and the beacon mechanism are those of features 3, 5 and 6; this feature adds places, two beacon kinds and a findings list, not new rules.
- Who emits `suggestion` and `finding` reports is a matter for the agents' definitions (`.claude/agents/`, which no agent edits) and `docs/Agent_Project.md`; the developer decides (research D9).
- The UI technology is chosen in feature 4 and its plan; nothing here depends on it.

## History

- 2026-12-16: developer decision, Scrooge goes to the building of the feature he audits; the audit office is the fallback (research R14). Amended the story, edge cases, FR-006, FR-008, FR-012 to FR-014, SC-001; new tasks T047-T058; the mockup board `Workplaces.dc.html` shows Scrooge at a building as the main case and the audit office as the fallback. Question left for the developer: whether Xavier should also go to the building of the feature he reviews (research D15).
- 2026-12-16: written Draft. Re-scoped the same day against 002 to 006, 008 to 010 and 012 (research R0); status set to Planned on the instruction of the developer's session; Wright-at-the-farm decision folded in. The old "T003 gate" (014 waits for 002 T037-T054) is satisfied: all of 002 T037-T057 are built and 002 is Done.
- 2026-12-16: In progress. Built T001-T020: characterization scenarios for Scrooge, Xavier, Wright and several Wrights (no gap found), the library `MarsTown.Workplaces` (open items, `places[].findings`, the `xavier-suggestion` and `scrooge-finding` beacon kinds, not yet registered in the game) and the report lines in `docs/Agent_Project.md`. 006's `IBeaconKind` gained `LabelFor` (default: the fixed label). New decision D14 (findings while Scrooge is home). Stopped at the T021 mockup gate.
- 2026-12-16: Built T047-T052: Scrooge's place is the building of the feature his report names, else the audit office (small edits in 003 `PlaceResolver` and 005 `ColonyPlaceDirectory`, `PresenceRules` note "no building for <feature>"); `OpenItem.Feature`; findings listed at the building of their feature, else the audit office. The findings-while-home decision is now D18, still pinned. Stopped at the T021 mockup gate.
- 2026-12-16: mockup `workplaces.png` approved. Built T022-T040 and T053-T054: offices at the old tiles (8, -4) and (12, -4) (old origin) drawn when a known agent lists their type, agents standing in them (roof cut away), Scrooge at a feature's building, Wrights on farm tiles in worktree-path order, the findings tag on the place that lists them, the triangle and pentagon desk beacons, hover text, grayscale checks; 9 golden candidates await the developer (T043). Not built from the board's guesses: the Xavier suggestions tag on the review office (G6, no data key), side labels with leader lines for Wrights (G9), a "0 findings" tag (G4).
- 2026-12-16: developer decision, the board `workplaces.png` is amended for new office tiles, in Watney coordinates (his data core is (0, 0); +tx down and right, +ty down and left): the audit office at (0, 2) and the review office at (4, 2), each 2 by 2 (the old origin: (0, -4) and (4, -4); before the change (8, -4) and (12, -4)). The tiles (4, 2) to (5, 3), kept free for the research facility (011), now lie under the review office: 011 must name another spot (not decided here). No overlap with the house row (ty 0), the buildings (tx 3 and up, ty 6 and up), the farm (tx -6 to -3) or the data core (0, 0). The board is AWAITING the developer's approval again for the new tiles only. New tasks T055, T056; the built Layout (8, -4), (12, -4) is out of date until T055.
- 2026-12-16: Amended after the developer's words (see the top): findings and suggestions are beacons over the offices and the desk screen goes away (spec 006 amendment, US6). Added FR-015 to FR-018, the Amendment A1 below, research R15 and D19 to D21, plan "Amendment" and tasks T057 to T066. Superseded: T052 (routing findings by feature), T054 and the tag parts of T030 and T031 (findings tag on a building), T034 (the two desk beacon shapes in `DeskPanel`), the candidates `desk-xavier-beacon`, `desk-scrooge-beacon` and `workplaces-findings`. Unchanged: Scrooge stands at the building of the feature he audits (T047-T051, T053), Xavier stands at the review office, Wrights on farm tiles. D18 (findings while Scrooge is at home) is closed: the beacon does not depend on where he stands. Mockup: spec 006's `beacons.png` (the beacons over the review office, the audit office and Watney).
- 2026-12-16: D11 decided by the developer ("Wright only works on the farm"): built T042: `docs/Agent_Workplaces.md` has `wright: farm` and the Scrooge and Xavier wording; `architecture-place` is removed from the registry (a report or `Workplace:` line still naming it is handled as a type not listed or not in the registry, pinned); tests and fixtures that used it as a real place now use the farm or `research-facility`.
- 2026-12-16: two developer layout decisions, one change set (004 T081, T082): "The feature buildings should move +2 in the ty direction to allow more whitespace between those buildings and the Office Buildings" and "Colony center should be at 0,2 and the offices should move in the tx direction". In Watney coordinates: the first building row moves from ty 6 to ty 8 (`Layout.BuildingFirstY` 8; buildings at (3, 8) in rows of four at pitch 3); the first alien site, level with it, from (15, 6) to (15, 8); the colony center (2 by 2) from the proposed (-2, 0) to (0, 2); the audit office from (0, 2) to (4, 2) and the review office from (4, 2) to (8, 2) (the same 2-tile gap, +4 tx each); the farm (tx -6 to -3, top ty 4), the data core (0, 0) and the house row (ty 0) stay; the farm's depth becomes max(4, 3 x rows + 3). Effects here: `Layout.WorkplaceTile` changes to the audit office (4, 2) and the review office (8, 2) (the old values (0, 2) and (4, 2) stay in the earlier lines of this History as the record of the earlier decision); the offices stay 2 by 2 and 2 tiles apart; the findings and suggestion beacons, Scrooge's fallback spot and the office roofs follow. The first building row is at ty 8 (Scrooge walks farther to a building). Owed: T067.

- 2026-12-16: amendment A1 built (Hodor) with 006's beacons: T057-T067 (all open findings at the audit office with their feature; `xavier-suggestion` over the review office, `scrooge-finding` over the audit office counting every open finding, a decision finding noted "needs a decision" and marked "!" in the list; no findings tag; the candidates `desk-xavier-beacon`, `desk-scrooge-beacon` and `workplaces-findings` retired). D18 closed, D19-D21 decided as recommended. T043 is met (the seven workplace images are approved).

## Amendment A1 (2026-12-16): findings and suggestions are beacons over the offices

- **FR-015**: Xavier's open suggestions MUST be one beacon (`xavier-suggestion`, a pentagon, the count) over the review office; it disappears when none is open. The place is the kind's `place` in 006's contract (`review-office`).
- **FR-016**: ALL of Scrooge's open findings MUST be one beacon (`scrooge-finding`, a triangle, the count of open findings, not only those needing a decision) over the audit office. A finding that needs the developer's decision is marked "!" and the words "needs a decision" in the list; the finding's feature is part of its text, not its place. `places[].findings` of `audit-office` lists every open finding (the tooltip of the office uses it); no other place has a `findings` key.
- **FR-017**: The scene MUST NOT draw a findings tag on a feature's building or on the audit office. Scrooge's figure still stands at the building of the feature his report names (FR-012).
- **FR-018**: When the audit office or review office is not drawn (no known agent lists its type), its beacon floats over Watney's data core with a tooltip naming the office (006 FR-016). Clicking either beacon opens 006's list panel with that kind selected; the actions are 006's.
- A finding or suggestion needs no desk action to be resolved here (D5 stays): it is resolved by the agent's `resolved` report.
- Decisions for the developer (research D19 to D21): D19 all findings count in the beacon (recommend yes, as said); D20 the Draft-spec and question beacons are 006's, not changed here; D21 the findings tag is dropped, nothing replaces it on the building (recommend yes).
