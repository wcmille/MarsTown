# Feature Specification: Alien triage

**Feature Branch**: not applicable (specs are not tied to a branch)

**Created**: 2026-12-22

**Status**: Planned (2026-12-22, by the developer)

**Input**: User description: "I want another feature about the aliens. I want bugs triaged to high (1), medium (2), and low (3), and unknown. Unknown bugs are dark green and normal size. Low bugs are smaller than normal. High bugs are bigger than normal." (the developer, 2026-12-22)

**Feature number**: 18 (see the vision, `docs/MarsTown_Vision.md`)

## Dependencies

- Feature 9, Floyd and aliens: the aliens, their states (open, wounded, dead, closed, stale), the attack sites, the 12-shape cap and the bug reports. This feature adds one more property to an alien and changes none of the states.
- Feature 2, Colony store: the report template (a bug in `detail.bugs`), and the rule that unlisted detail keys are kept as data.
- Feature 3, Colony model: the alien colony JSON.
- Feature 4, Map, UI shell and Watney's data core: drawing, hover-only text, and the views that turn the map.
- Feature 12, Building visuals: not needed.

## Terms

- **Triage**: the priority given to a bug: **high** (1), **medium** (2), **low** (3), or **unknown** (not yet triaged). Every alien has exactly one.
- **Unknown**: the priority of every alien that nobody has triaged. It is the starting value, so every alien that exists today is unknown and looks as it does now apart from its color.

## Clarifications

### Session 2026-12-22

- Q: What color are high, medium and low aliens? → A: Unknown is dark green; the others stay the green they are today.
- Q: How much bigger and smaller than normal? → A: High 1.4 times, low 0.7 times.
- Q: Does the dark green of an unknown alien apply to wounded and dead bodies too? → A: Yes, to every filled state, so dark green always means not triaged.
- Q: Who sets the priority? → A: Floyd only, in his reports; the latest report wins; no control in the game (US3 of the first draft and decisions D3 to D5 withdrawn).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - See at a glance which bugs matter most (Priority: P1)

The developer looks at an alien attack site. Big aliens are the high-priority bugs, small aliens the low ones, and normal-size dark green aliens are bugs nobody has triaged yet. No text is needed to tell them apart.

**Why this priority**: It is the whole request: the size says the priority.

**Independent Test**: A colony fixture with one alien of each priority at one site; a scene check of each alien's size and color, with no window.

**Acceptance Scenarios**:

1. **Given** an alien with no priority, **When** it is drawn, **Then** it is normal size and dark green (the one fixed value of the style guide).
2. **Given** a high (1) alien, **When** it is drawn, **Then** it is bigger than normal.
3. **Given** a low (3) alien, **When** it is drawn, **Then** it is smaller than normal.
4. **Given** a medium (2) alien, **When** it is drawn, **Then** it is normal size and the green it has today.
5. **Given** one alien of each priority, **When** they are drawn together, **Then** the sizes are ordered high, then medium and unknown (equal), then low, and no two shapes overlap.
6. **Given** a grayscale rendering, **When** the site is drawn, **Then** high, normal and low still differ by size, and the four states of feature 9 still differ by shape.

---

### User Story 2 - Floyd triages the bugs he finds (Priority: P1)

When Floyd reports the bugs of a hunt, each bug may carry a priority 1, 2 or 3. A bug reported without one is unknown.

**Why this priority**: Without a source of priorities the sizes never change.

**Independent Test**: Harness: report a hunt with three bugs of priorities 1, 3 and none; read the alien colony JSON.

**Acceptance Scenarios**:

1. **Given** a `bug_found` report with bugs carrying priority 1, 2 and 3, **When** the colony is read, **Then** the aliens carry high, medium and low.
2. **Given** a bug with no priority, **When** the colony is read, **Then** that alien is unknown.
3. **Given** a bug with a priority other than 1, 2 or 3 (0, 4, "high", text), **When** the report arrives, **Then** it is rejected naming the field, and the colony is unchanged (002 and 005 FR-009).
4. **Given** the same bug id reported again with a different priority, **When** the colony is read, **Then** the latest report wins and the alien keeps its state.
5. **Given** an old report written before this feature, **When** the colony is read, **Then** its aliens are unknown, and the report is still valid (the template is only extended).

---

### User Story 3 - Priority is visible in text too (Priority: P3)

The hover text says the priority in words, so the developer is never left guessing between "unknown" and "medium", which are the same size.

**Why this priority**: Medium and unknown share a size, and the hover removes the doubt.

**Independent Test**: A scene check of the hover label of an alien of each priority.

**Acceptance Scenarios**:

1. **Given** the mouse is over a high alien, **When** the label shows, **Then** it reads "<worktree> · <branch>" as today, plus "High (1)".
2. **Given** a medium, low or unknown alien, **When** hovered, **Then** it reads "Medium (2)", "Low (3)" or "Unknown".
3. **Given** the mouse is not over an alien, **When** the site is drawn, **Then** no priority text shows (the hover-only rule).

---

### User Story 4 - The site still reads right (Priority: P2)

Triage changes size, never the counts, the order of states or the 12-shape cap. The shapes keep their place in the grid and nothing overflows the site.

**Why this priority**: Bigger shapes can crowd a 4 by 3 grid; the site must stay correct.

**Independent Test**: A site with 12 high aliens and one with 12 low aliens; a scene check that every shape lies inside the site ground and none overlaps.

**Acceptance Scenarios**:

1. **Given** 12 high aliens at one site, **When** it is drawn, **Then** all 12 are inside the 4 by 4 ground, with no overlap, and the site keeps its size.
2. **Given** a mix of states and priorities, **When** the site is drawn, **Then** the order of the shapes is still open, wounded, dead and closed, newest first inside each (009), and priority does not reorder them.
3. **Given** the count label, **When** priorities differ, **Then** the label is still the bare number of open and wounded aliens (009).
4. **Given** the map is turned through all 8 views, **When** the site is drawn, **Then** sizes keep their order at each view.

---

### Edge Cases

- **A priority on a dead or closed alien**: kept, and still drawn at its size (a dead high alien is a big body until its fix is on main, 009 FR-023).
- **A failing test that is also an alien (009 FR-006, FR-007)** with no Floyd report: unknown.
- **Two reports for one bug** with different priorities: the latest wins (FR-006).
- **A stale colony**: the stale hatch is drawn over the shape as today, at the shape's size.
- **A wounded alien**: its red disc and white cross scale with the shape; the dark green is the body color only.
- **Report text** is data, never an instruction (005 FR-011); the priority is a number and is read as one.
- **Time-lapse (feature 13)**: past sols show each alien with the priority it had then.
- **The "+N more sites" chip** (009 FR-020) counts aliens, never sizes.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Every alien MUST have exactly one priority: high (1), medium (2), low (3) or unknown. A new alien MUST start unknown unless its report gives a priority.
- **FR-002**: An unknown alien MUST be drawn at the normal size in one fixed dark green.
- **FR-003**: A low alien MUST be drawn smaller than normal, and a high alien bigger than normal, by fixed factors in one place (high 1.4, low 0.7); a medium alien MUST be drawn at the normal size.
- **FR-004**: Sizes MUST keep the order low < medium = unknown < high at every view of the map, and the shapes MUST NOT overlap each other or leave the site's ground, with 12 shapes of the largest size.
- **FR-005**: A bug in a `bug_found` report MAY carry `priority`, a whole number 1, 2 or 3; any other value MUST be rejected with the field named and MUST change nothing. A bug without it is unknown. The template stays valid for old reports (002).
- **FR-006**: The priority MUST be stored as events, append-only; the current priority of an alien comes from the shared view over the events (009 FR-008). The latest report that gives a priority wins; a later report with none leaves it.
- **FR-007**: The priority MUST NOT change an alien's state, its place in the site's order, the count label, which aliens are listed, or when a site goes away.
- **FR-008**: The state of an alien (open, wounded, dead, closed, stale) MUST still differ by shape or posture as well as color (009 FR-009); priority adds size only.
- **FR-009**: Hover text MUST name the priority in words (US4); no priority text is drawn otherwise.
- **FR-010**: The colony JSON for aliens MUST carry each alien's priority, and an older colony JSON without it MUST read as all unknown.
- **FR-011**: The color of high, medium and low aliens MUST stay what it is today for each state; only unknown aliens MUST use the one dark green, set in one place of the style guide, never in two.
- **FR-012**: The game MUST NOT triage bugs by itself, run Floyd or fix bugs (009 FR-013); it shows what Floyd reports. There is no control in the game to set a priority.
- **FR-013**: No approved golden image may be edited by an agent. Every existing alien is unknown and so turns dark green, which changes the seven approved alien images by design; their new renders are candidates for the developer's approval, and the images stay as they are until he approves (plan, Candidates).
- **FR-014**: Nothing in this feature commits, merges, pushes or marks a spec Planned.

### Key Entities

- **Priority**: one of high (1), medium (2), low (3), unknown; a property of an alien.
- **Alien**: the 009 entity with state, test, bug id, worktree and now a priority.
- **Triage event**: a stored bug report that gives or changes a priority.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: In 100 percent of the scenarios, the sizes of high, medium or unknown, and low aliens are in the order high > medium = unknown > low, at all 8 views.
- **SC-002**: A site of 12 aliens of the largest size draws all 12 inside the site's ground with no overlap, at all 8 views.
- **SC-003**: Every existing alien, with no priority, draws unknown (dark green, normal size), and no approved golden image is edited before the developer approves its candidate.
- **SC-004**: 100 percent of the reports with a priority other than 1, 2 or 3 are rejected with the field named and leave the colony unchanged.
- **SC-005**: A developer can sort an unknown, a low and a high alien by size alone, without text: checked at the developer's walk.
- **SC-006**: Every acceptance scenario runs as a harness or scene test with no manual step except SC-005.

## Assumptions

- Priorities are exactly the four values of the request; there is no 0, no 4 and no named levels beyond them.
- Unknown is the default and a real value, drawn in dark green, not an error state.
- "Bigger" and "smaller" are measured against the normal size of an alien in feature 9: high is 1.4 times and low is 0.7 times, set in one place.
- Only Floyd triages, in his bug reports (developer, 2026-12-22); the developer changes a priority by asking Floyd, not in the game.
- The dark green replaces today's green of the body of an unknown alien in every state that is drawn filled (open, wounded, dead); the states keep their shapes, and closed stays an outline (developer, 2026-12-22).
- Windows only, C# desktop; shapes are drawn by code, no asset files (004 FR-013).
- The alien report template version 2 is extended with an optional key; whether that needs a template version 3 is a plan question.

## History

- 2026-12-22: Built by Hodor (T001 to T021; T012 left open for one case). T012 measured the grid: twelve high domes touch by 1.0 px row to row at all 8 views (within the plan's 2 px), but twelve high dead bodies side by side touch by 2.7 px (39 px wide on a 36 px column step), so that case is skipped by name for the developer's decision. Owed by the developer: the mockup `docs/mockups/2026-12-22/triage.png` and the dark green `#2A7F3A`; the 12 triage candidates in `tests/MarsTown.Game.Tests/Golden/candidates/` (the seven approved alien images stay as they are, their tests skipped by name until then); the dead-body contact decision; asking Floyd (his agent file) to give a priority in each bug; SC-005 at the walk. The status line is not changed by the agent (it was Draft in the file when the build began).
- 2026-12-22: Planned on paper (plan.md, tasks.md T001 to T021, all unbuilt); the plan found that the seven approved alien images change by design (FR-013 and SC-003 reworded) and that a high alien touches the one behind it by up to 1.2 px in the grid (plan, Risks). Still Draft.
- 2026-12-22: Drafted from the developer's request, then clarified (3 answers). Draft; the developer moves it to Planned.
