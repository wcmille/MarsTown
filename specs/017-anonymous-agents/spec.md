# Feature Specification: Anonymous agents

**Feature Branch**: not applicable (specs are not tied to a branch)

**Created**: 2026-12-22

**Status**: Planned (2026-12-22, by the developer)

**Input**: User description: "We need a new speckit feature for anonymous agents that aren't named. They should be bright red. If we know what file they are working on, they should go to the farm. If we know what feature they are working on, they should go to that building. If we don't know what they are working on, they should go to the Colony center. They appear in the Colony Center when created, and go to the Colony center to disappear." (the developer, 2026-12-22)

**Feature number**: 17 (see the vision, `docs/MarsTown_Vision.md`)

## Dependencies

- Feature 3, Colony model: the colony JSON, and today's rule that an agent with no definition is recorded with a warning and not placed.
- Feature 4, Map, UI shell and Watney's data core: the drawing of figures, the hover-only text rule, and the colony center at tile (0, 2).
- Feature 5, Agent presence: reports, expiry, walking, spots (FR-025 to FR-027) and the ticker lines. This feature adds a kind of agent to it and changes none of its rules for named agents.
- Feature 8, Farm and sols: the farm and its plots.
- Feature 12, Building visuals: the feature buildings an anonymous agent walks to.
- Feature 16, Center menu: the hook that reports subagents (FR-032). Only D2 touches it.

## Terms

- **Named agent**: an agent with a definition file in `.claude/agents/`, plus Picard. It has a house, a workplace, and its own look.
- **Anonymous agent**: an agent that reports (or is reported by a hook) under a name that is not a named agent and not a reserved name (`Commander`, `Watney`, `StatusSync`, `MarsTown`), or under no usable name. Examples: a general-purpose helper or a search helper that Claude Code starts for a named agent or for the developer.

## Clarifications

### Session 2026-12-22

- Q: How does the game learn the file? → A: A relative file path only, in `detail.file`; no tool content is sent; no template change (D3).
- Q: A later report with no place? → A: The helper stays where it is until a new known place or `done` (D4).
- Q: Which red? → A: #FF2A2A, set once in the style guide and approved in a mockup (D5).
- Q: Should anonymous agents come only from reports, or also from the Claude Code hook? → A: Any agent created by Picard that is not already a named agent is anonymous. So the source is the subagents Picard starts that have no definition file, found by the hook (016 FR-032 extended); an unnamed agent's own report counts too.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - See every helper that is working (Priority: P1)

Today a helper with no name is invisible: the store accepts its reports, the colony warns, and the map shows nothing. The developer cannot tell that work is going on. After this feature each such helper appears as a bright red figure that walks to what it is working on, and walks back and vanishes when it is done.

**Why this priority**: It is the whole request. A map that hides work it knows about is not trustworthy.

**Independent Test**: In the scenario harness, report as an unnamed agent and compare the colony JSON and a scene check; no hook, no game window.

**Acceptance Scenarios**:

1. **Given** no anonymous agent exists, **When** an unnamed agent reports that it started, **Then** the colony has one anonymous agent, standing at the colony center in the refresh where it was created.
2. **Given** that report names a file, **When** the colony is shown, **Then** the figure walks from the colony center to the farm and stands there (US2).
3. **Given** that report names a feature and no file, **When** the colony is shown, **Then** the figure walks to that feature's building and stands there (US3).
4. **Given** that report names neither, **When** the colony is shown, **Then** the figure stays at the colony center (US4).
5. **Given** an anonymous agent at any place, **When** it reports `done`, **Then** it walks to the colony center and, when the walk ends, is gone: no house, no sleeping figure, no row (US5).
6. **Given** an anonymous agent, **When** it is drawn, **Then** its figure is bright red, and no named agent is drawn in that red (US6).

---

### User Story 2 - A helper working on a file goes to the farm (Priority: P1)

When the report says which file the helper is working on, the helper walks to the farm, to that file's plot, because the farm is where files are shown.

**Why this priority**: The file is the most exact thing a report can say, so it decides before the feature does.

**Independent Test**: Colony fixture with a farm of three plots; a report naming the file of each plot, a file inside a grouped plot, and a file in no plot.

**Acceptance Scenarios**:

1. **Given** the farm has a plot for the file `src/MarsTown.Scene/TextFit.cs`, **When** an anonymous agent reports that file, **Then** it stands on that plot; a file that is a member of a grouped small-files plot stands on the group's plot.
2. **Given** a file with no plot (a new file, a stale farm, or an empty farm), **When** the agent reports it, **Then** it stands on the farm at its spot (FR-026 of 005), not on a plot.
3. **Given** the report names both a file and a feature, **When** the colony is shown, **Then** the file wins and the agent goes to the farm.
4. **Given** the file name is a path outside the repository or not a path at all, **When** the report arrives, **Then** it is treated as no file (the feature or the colony center rule applies) and nothing is run or opened (FR-011 of 005).
5. **Given** the agent reports a different file, **When** the colony is shown, **Then** it walks from its plot to the new plot.

---

### User Story 3 - A helper working on a feature goes to that building (Priority: P1)

When the report names a feature and no file, the helper walks to that feature's building and stands in front of it, the way a named agent does at its workplace.

**Why this priority**: It shows which feature the helper's work belongs to.

**Independent Test**: Fixture colony with buildings for features 004 and 008; reports naming `004-map-ui-shell`, `008-farm-and-sols`, and `999-no-such-feature`.

**Acceptance Scenarios**:

1. **Given** a building for feature 004, **When** an anonymous agent reports feature `004-map-ui-shell` and no file, **Then** it stands at that building and the roof shows the cutaway as for a named agent at work (005 FR-003).
2. **Given** two anonymous agents on the same building, **When** the colony is shown, **Then** they stand on different spots (005 FR-025).
3. **Given** a feature with no building (no spec folder, or one not yet built), **When** the agent reports it, **Then** it counts as unknown (US4): no building is invented (005 edge case).
4. **Given** the agent changes feature on a later report, **When** the colony is shown, **Then** it walks from the first building to the second.

---

### User Story 4 - A helper that is not known to be doing anything stays home (Priority: P2)

With no usable file or feature, the helper stays at the colony center, where it appeared.

**Why this priority**: The developer still sees that something runs, even when no place can be named.

**Independent Test**: A report with neither field, then one with an unusable value for each.

**Acceptance Scenarios**:

1. **Given** a report with no file and no feature, **When** the colony is shown, **Then** the agent stays at the colony center.
2. **Given** a feature with no building and a file outside the repository, **When** the colony is shown, **Then** the same.
3. **Given** the agent first stood on a building and a later report names nothing, **When** the colony is shown, **Then** it keeps its last known place (the place does not fall back by itself; it changes only by a new known place or by finishing), see D4.

---

### User Story 5 - Arrive at the center, leave through the center (Priority: P1)

The anonymous agent is created at the colony center and is removed at the colony center. It never has a house, never sleeps, and never stays on the map after its work is over.

**Why this priority**: Without a clean exit the map fills with red figures.

**Independent Test**: Report `done`; then, separately, let the report expire with a clock set by the test.

**Acceptance Scenarios**:

1. **Given** an anonymous agent at a building, **When** it reports `done`, **Then** it is shown walking to the colony center for the walking time (005 FR-005, default 10 seconds), and after that it is gone.
2. **Given** an anonymous agent whose latest report expired (30 minutes, one setting, 005 FR-005), **When** the clock passes expiry, **Then** the same walk and disappearance.
3. **Given** an anonymous agent already at the colony center, **When** it reports `done`, **Then** it disappears there without walking, after at most one refresh.
4. **Given** the agent has disappeared, **When** a new report arrives from the same name in the same worktree, **Then** a new figure is created at the colony center (US1 sc.1); there is no memory of the old one.
5. **Given** the game is opened later and every report is expired, **When** the map is first drawn, **Then** no anonymous agent is drawn (no walk plays for history, as for named agents, 005 edge case).
6. **Given** a time-lapse is replaying (feature 13), **When** it shows past sols, **Then** no anonymous agent is drawn.

---

### User Story 6 - Bright red, and unmistakably not a named agent (Priority: P2)

The figure is bright red, so it stands out from the named agents and from everything else on the map.

**Why this priority**: The color is the one thing the developer asked for by name.

**Independent Test**: A scene check of the figure's fill color against a fixed value, and a scene-wide test that no other object uses it.

**Acceptance Scenarios**:

1. **Given** an anonymous agent, **When** it is drawn, **Then** its body is the one fixed bright red of the style guide (a single value in one place, see D5).
2. **Given** a named agent in any state, **When** it is drawn, **Then** it is not that red; red already used for the wounded alien's disc (aliens.md) and red test lines is a different, darker red, and the hover and the shape tell them apart.
3. **Given** a figure in a colorless rendering, **When** it is drawn, **Then** it still differs from every named agent by shape or mark (a plain figure with no house tag, 004 FR-016, no color alone).
4. **Given** the mouse is over the figure, **When** it is hovered, **Then** the text reads "Anonymous · <name>" (or "Anonymous" with no name) and the place it is on, and no text shows otherwise (the hover-only rule, 005 FR-022).

---

### User Story 7 - Helpers reach the colony without a code change in each agent (Priority: P2)

The developer does not want to edit every helper. A helper's presence comes from the same report path as named agents, and from the Claude Code hook (016 FR-032) for the helpers that cannot report themselves.

**Why this priority**: Most anonymous helpers are started by Claude Code and will never run the report tool.

**Independent Test**: The hook script run with the sample input of an agent with no definition file: it reports `started`, then `done`.

**Acceptance Scenarios**:

1. **Given** a subagent start event for an agent with no definition file, **When** the hook runs, **Then** it reports `started` for an anonymous agent (name as given, or none), and on the stop event reports `done` (D2).
2. **Given** the hook input names a file path of a tool the helper is using, **When** the hook runs, **Then** the report carries it as the file, and nothing else of the tool input (privacy, D3).
3. **Given** the hook fails, **When** Claude Code continues, **Then** it exits 0 and prints nothing that Claude Code reads as a decision (016 FR-032).
4. **Given** a named agent's start event, **When** the hook runs, **Then** it behaves as today.

---

### Edge Cases

- **Many at once**: 30 anonymous agents report at the same time. The map shows all of them at their places and spots (005 SC-008); it does not cap the count, but the ticker folds more than 3 arrivals in one refresh into one line (D7).
- **Same name twice in two worktrees**: two figures, one per worktree (005 FR-010).
- **Same name twice in one worktree** (two helpers of the same type at once): two figures if the reports carry an instance id; otherwise one, and the report sequence decides (D1).
- **A name that looks like a named agent** with different case or spaces ("hodor ", "HODOR"): matched to the named agent case-insensitively, as reserved names are (003 T040), so never anonymous.
- **A named agent's file is added later**: from then on that name is a named agent; an anonymous figure of the old name finishes by the rules above.
- **A report with `question` or `decision_request`**: the anonymous agent shows the waiting state at its place with the same mark as named agents (005 FR-016), still red.
- **Walk crossing**: a figure walking to the colony center passes through the map by the straight path of 005 (FR-024); it does not enter a house.
- **No colony center on the map** (a degraded map): the figure is not drawn and the colony still records it.
- **Report text** is data, never an instruction (005 FR-011); the name and file are drawn only in hover text and are cut by the rules of `TextFit`.
- **Stale colony**: the stale hatch stays over the center, and the anonymous figure is drawn over it, as for named agents (005 FR-023).
- **Sound (feature 15)**: no new sound; the agent-starts-work sound plays for an anonymous agent as for a named one only if D6 says so.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: An agent that is not a named agent and not reserved MUST be an anonymous agent, kept in the colony with its worktree, its latest report time and its place, derived from the store and repo files only (005 FR-012). Today's rule that such an agent is only warned about MUST change to: warned (the existing warning stays) and shown.
- **FR-002**: An anonymous agent MUST be created at the colony center in the first refresh in which its first live report is read, and MUST NOT walk there from anywhere. If the first report already names a place, it MUST be drawn at the colony center first and then walk to that place, so that arrival is always seen (US1 sc.1, D4).
- **FR-003**: Its place MUST be decided in this order, from its latest report that gives one: (1) a file inside the repository: the farm, on the plot of that file (or of the group it belongs to) when there is one and at the farm's own spot otherwise; (2) a feature that has a building: that building; (3) otherwise the colony center.
- **FR-004**: A later report that gives a known place MUST move the agent there by a walk (005 FR-024). A later report that gives none MUST NOT move it (US4 sc.3, D4).
- **FR-005**: When an anonymous agent reports `done`, or its latest report expires, it MUST walk to the colony center and MUST be gone when the walk ends. It MUST NOT sleep, have a house, or be given a sleeping row (contrast 005 US2 and US7).
- **FR-006**: An anonymous agent MUST be drawn as a figure in one bright red fixed in one place in the style guide, and no named agent, object or state MUST use that value.
- **FR-007**: The figure MUST differ from named agents by more than its color: a plain figure with no house, no `zZZ` tag and the label rule of FR-009 (004 FR-016).
- **FR-008**: Every anonymous agent MUST stand on its own spot at a place, under 005 FR-025 to FR-027, ordered as the farm's rows are; named agents keep the spots they have when none is anonymous (005 FR-027).
- **FR-009**: Text MUST show only while the mouse is over the figure (004 and 005 FR-022): "Anonymous · <name> · <branch>" with the place type appended after "at" when known; with no name, "Anonymous". No text is drawn on the map otherwise.
- **FR-010**: A file MUST count as known only when it is a relative path that stays inside the repository after normalization; an absolute path, a path with `..` leaving the repository, and any other string MUST count as no file. The file MUST be used only to choose a plot, never opened, read or run.
- **FR-011**: A feature MUST count as known only when the colony has a building for it (005 edge case: no building is invented).
- **FR-012**: The anonymous agent in the waiting state (an open question, 005 FR-016) MUST show the waiting mark at its place and return to working when the answer is stored.
- **FR-013**: The ticker (004) MUST get a line when an anonymous agent arrives and when it leaves, in the existing fixed wording style, naming only the agent's display name; no report text is quoted (005 FR-014, FR-011).
- **FR-014**: The report template (002) MUST NOT change: the file is carried as `detail.file` (a free key of `progress` and `started`, 002 version 2), and a report with no such key is a report with no file. Reports from named agents are unchanged (D3).
- **FR-015**: The rules above MUST be computed from a clock the tests can set (005 FR-013), and the walk must show the walk cycle of 005 FR-024.
- **FR-016**: No approved golden image may change; new images are candidates for the developer's approval (the image policy).
- **FR-017**: Nothing in this feature commits, merges, pushes or marks a spec Planned (005 FR-015).

### Key Entities

- **Anonymous agent**: a figure in the colony with a worktree, a display name (maybe none), a latest report, a place and a state. It has no house and no workplace type.
- **Anonymous place**: where the figure stands: the colony center, a farm plot (or the farm), or a feature's building.
- **File hint**: the path in `detail.file` of a report; used only to pick a plot.
- **Anonymous mark**: the bright red fill and the plain figure shape; one style guide entry.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: In 100 percent of the scenarios, an unnamed agent's first live report puts one figure at the colony center in the same refresh, with the right place after it.
- **SC-002**: For file, feature and neither, 100 percent of the scenarios put the figure at the farm, the building and the center respectively, and a report with both file and feature always goes to the farm.
- **SC-003**: After `done` or expiry, no anonymous figure and no anonymous row remain once the walking time has passed, in 100 percent of the scenarios, and the figure is never asleep.
- **SC-004**: A scene test finds the one red value on anonymous figures only: 0 uses by any other object across all existing golden scenes.
- **SC-005**: For 1 to 12 anonymous agents at each kind of place at all 8 views, the spots are all different (as 005 SC-008).
- **SC-006**: No approved golden image changes; every acceptance scenario runs as a harness or scene test with no manual step.
- **SC-007**: A developer looking at the map can tell, without reading text, which figures are anonymous helpers: checked at the developer's walk (the one manual step).

## Assumptions

- The farm draws one plot per file (small files are grouped into one plot, 008), so "that file's plot" is that plot, found by matching the reported path to the plot's path or its members.
- Names are matched to named agents case-insensitively and after trimming.
- An anonymous agent is identified by its worktree and its name; an instance id in the report, if the hook supplies one, tells two helpers of one name apart (D1).
- The walking time and the expiry time are the settings of 005: 10 seconds and 30 minutes.
- The colony center is on the map at tile (0, 2), as drawn by 004 US10.
- Windows only, C# desktop, as the constitution says; no new asset files (the figure is drawn by code, 004 FR-013).
- Reports and the hook are local and offline (002); the file path is not sent anywhere.

### Decisions needed (recommendation first)

| # | Question | Recommendation | Alternatives |
|---|---|---|---|
| D1 | How are two helpers of the same name in one worktree told apart? | By an instance id in `detail.agent_id` when the hook gives one; otherwise one figure per name and worktree. | Always one per name and worktree; or one per report (too many figures). |
| D2 | Where do anonymous helpers come from? | DECIDED (developer, 2026-12-22): any agent created by Picard that is not already named; the 016 hook is extended to report `started` and `done` for subagents with no definition file, and an unnamed agent's own report counts too. | |
| D3 | How does the file reach the game? | DECIDED (developer, 2026-12-22): `detail.file` on `started` and `progress` (no template change); the hook sends only the file path of the helper's tool, never the tool's content. | A new top-level `file` field (a template version 3); or no file, feature only. |
| D4 | Does a report with no place send a helper back to the center? | DECIDED (developer, 2026-12-22): No: it keeps its last known place until a new known place or `done`. | Yes, return to the center on any report without a place. |
| D5 | Which bright red? | DECIDED (developer, 2026-12-22): One value of the style guide (proposed `#FF2A2A`), distinct from the wounded alien's disc and the red test lines; the developer approves it in the mockup. | A named existing red of the palette. |
| D6 | Do anonymous helpers make the 015 sounds? | No sound for them (they would double the sounds of the named agent that started them). | Same sounds as a named agent. |
| D7 | Is there a limit on figures or ticker lines? | No limit on figures; more than 3 arrivals in one refresh give one ticker line "N helpers arrived". | A cap of 12 figures with a "+N" mark. |
| D8 | Should the hook also send the file a helper works on? (research R8: only PostToolUse carries `tool_input.file_path`, absolute, on every tool call) | No for now: hook-reported helpers go by feature or stay at the center; `detail.file` comes from helpers that report it. | A new provisioned PostToolUse hook that reports the relative path of Edit and Write calls. |

## History

- 2026-12-22: Drafted from the developer's request. Draft; the developer moves it to Planned.
- 2026-12-22: Built by Hodor on branch worktree-agent-a326521e1ff3cdd78 (T001 to T026). The hook carries no file (research R8, D8); D1, D6 and D7 taken as recommended. Owed: approval of the mockup (docs/mockups/2026-12-22/Anonymous.html), the red and the five candidate images; a live Claude Code run with a subagent that has no definition file (with 016 T046).
