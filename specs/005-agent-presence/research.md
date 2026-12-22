# Research: Agent Presence

All items resolved; none left as NEEDS CLARIFICATION. Items marked PROPOSAL are technology or hard choices for the developer; the plan follows the recommendation until told otherwise.

## R1 Where presence is computed
- **Decision**: In C# in `MarsTown.Presence`, from store history plus the clock. Pure function of (events, agent definitions, place directory, settings, now).
- **Rationale**: The expiry-plus-walking rule is time based and needs the injected clock (FR-013); 002's SQL views give only "on" or not, not "walking" or "done recently".
- **Alternatives**: More SQL views (cannot represent walking time or place validation against agent files).

## R2 State rules
- **Decision**: From each (agent, worktree) latest report, with `now`:
  - age >= expiry and age < expiry + walk: `walking` (home bound);
  - age >= expiry + walk, or no report: `sleeping`, in the house;
  - kind `done`: walking from the report time, sleeping after walk seconds (the expiry does not apply);
  - kind `question` (no `detail.request`) with no `answer` for it (the question is in `v_open_questions`): `waiting`, at the place;
  - any other presence kind (started, progress, decision, bug_found, suggestion, finding, decision_request): `working` at the place. The kinds `narration`, `spec_status`, `answer`, `decision_acted`, `test_result`, `alien_closed` and `resolved` are not presence (the store views skip them) and never change an agent's state. Reserved agent names (`Commander`, `Watney`, `StatusSync`, `MarsTown`) have no presence row.
  - an expired agent that reports again is `walking` from the house to the place for walk seconds after the new report, then `working` (US2.4);
  - Picard is always `working` at the colony center (R5).
- **Rationale**: Matches US1.2, US2, US3, FR-005, FR-016.

## R3 Which events are read
- **Decision**: Only events recorded within twice the expiry plus the walk before now (`PresenceRules.ReadStart`), through the 002 history query (`--since`). Older reports mean asleep, so nothing earlier can change the picture.
- **Rationale**: Bounds the read on a store of tens of thousands of events. The answer's start time uses one extra filtered history read (P3).

## R4 Walking time setting
- **Decision**: Read `walk_seconds` from 002's `settings` table; default 10 when absent. No schema change in this feature.
- **Rationale**: Spec says same settings place as expiry; avoids editing 002's schema. PROPOSAL P2 below.

## R5 Identifying Picard
- **Decision** (amended 2026-12-22): The agent named Picard, without regard to case, never expires and stays at the colony center. Reports naming a different place for him are ignored for place. An agent whose `Workplace:` list is exactly the colony center is a normal agent.
- **Rationale**: Spec FR-006. Matching the `Workplace:` list (the earlier decision) kept Newton, Warhol and Braun at the center forever, because Starcross lists them with `colony-center` (developer, 2026-12-17: an agent without a workplace uses the command center).
- **Alternatives**: match the workplace list (superseded; shown wrong on Starcross).

## R6 Test project
- **Decision**: Scenarios and unit tests go in `tests/MarsTown.Store.Tests/Scenarios/Presence/` because the harness is there.
- **Alternatives**: a new test project that references the other test project (xUnit discovery and build churn); move the harness to a shared project (a refactor owed by nobody yet).

## R7 Animation table
- **Decision**: `AnimationTable` is an immutable map from the `AgentState` enum to an `AnimationId` enum (Welding, Walking, Sleeping, StandingWithQuestionMark). A test enumerates `Enum.GetValues<AgentState>()` and fails naming any state without an entry. Placeholder drawing is a separate class in the UI project keyed by `AnimationId`; each placeholder differs by shape and by a text tag, not by color alone (004 FR-016).

## R8 Ticker lines
- **Decision**: Lines come from diffing the previous and the current snapshot: new place = arrival, place gone = departure, live to walking by expiry = expiry. The UI keeps the previous snapshot; the library holds none (FR-012).

## R9 Walking drawing (moved to plan by the spec checklist)
- **Decision**: The figure moves in a straight line from place to house over the walking time, by linear interpolation of `now` between walk start and walk end; no trail. Its position is a pure function of the snapshot, so golden images are stable.
- **Alternatives**: jump with a trail (simpler, less readable).

## R10 Feature with no spec (moved to plan by the spec checklist)
- **Decision**: A valid report naming a feature with no spec is shown at a generic work spot of that place type beside the colony center area, with a note "no spec for <feature>". No building is invented. Place directory returns `IsGeneric = true`; the spot's layout is a UI decision after the mockup.

## Proposals for the developer

- **P1 (question and answer link)**: SETTLED by the reconciliation (2026-12-16) in favor of feature 006, as this proposal itself allowed. "Waiting for a decision" starts with a `question` report (without `detail.request`) and ends when that question has an `answer` event (`detail.question_id` = the question's event id, actor `commander`), that is, when it leaves the view `v_open_questions` ([002 template-v2.md](../002-colony-store/contracts/template-v2.md) 4.4, 4.5). A `question` with `detail.request` (Belle's download request) is not a developer question and does not make an agent wait. This feature makes no store change and writes no kind.
- **P2 (walking time storage)**: `walk_seconds` row in the existing `settings` table, default 10, absent by default. Recommendation: accept (no change to 002).
- **P3 (the "since when" time)**: the time of the agent's latest `started` report for that feature or worktree, else its first report in the window. Recommendation: accept.
- **P4 (UI waits)**: placeholder drawing and golden-image tasks wait for an approved mockup of agents asleep and at work (Picard note 4). No download is needed: MonoGame is cached.
- **P5 (who owns "current place")**: CHANGED by the reconciliation: 005 depends on 003, so 003 cannot call this feature. 003's `agents[].place` (its rule R6: at the place of a live report, else home) stays as the resting place and the map anchor. This feature adds richer rows (state, walking, since, note) as `agents[].presence` through 003's colony-JSON contributor hook ([002 template-v2.md](../002-colony-store/contracts/template-v2.md) section 9). Where the two differ (walking between place and house), the `presence` row is the one the UI animates and `place` is where the agent is at rest. Recommendation: accept.
- **P6 (test location)**: see R6. Recommendation: accept now, move the harness to a shared project in a later refactor (Wright).

## Amendment 2026-12-16: agents sleep inside their houses (US7)

Read before the amendment: `PresenceDrawing.Sleeping` draws a lying figure on the house spot (the tile in front of the door, feet on its middle) with zZZ 70 pixels above; `AgentDrawing.House` always draws a roof; `PresenceDrawing.Occupied` opens buildings only (`inside_building`); `PresenceCalculator.Snapshot` keeps only awake rows of an agent, and one sleeping row when none is awake. The detail board is `docs/mockups/2026-12-16/sleeping.png`.

### R11 The house cutaway
- **Decision**: a house with a sleeper inside loses its four roof triangles. In their place go the open roof line of a building cutaway (a dashed amber outline of the eaves diamond, `Palette.Cutaway`, the part named `cutaway` as `BuildingDrawing.Roof` names it) and a floor: the eaves diamond filled with the house color at 38 percent (`Palette.Shade`). Walls, door, label (hover only) and stale mark stay. The sleeper, a separate object of rank 1, is drawn after the house and so over the floor and over the stale hatch.
- **Rationale**: the developer asked for the same cutaway as every other building (FR-003, 004 FR-007). A building cutaway has no floor fill because the building walls and floors show through; a house has one floor, so the dark floor makes the open roof read as a room.
- **Alternatives**: the 012 cutaway sprite (a sprite is sized to a building footprint of 2 by 2 tiles, houses are 1 by 1; the sprite pipeline can add a house cutaway later without changing the data); drawing the figure through the closed roof ("x-ray", as the first Agents board said "roof closed"). The second is superseded by the developer's decision.

### R12 Several worktrees in one house (D2)
- **Facts**: houses are per agent name (`house:hodor`), the figures are per presence row, and rows are per worktree (FR-010). Today an agent with any awake row has only its awake rows, so a worktree that walked home and fell asleep while a sibling still works would vanish at the end of its walk, and the house would show nobody although a figure just walked in.
- **Decision (recommended)**: keep a sleeping row for each worktree whose walk home ended less than `sleep_minutes` ago (default 60, the existing `settings` table, no schema change) while a sibling row is awake or walking. With no sibling awake the house shows one unlabelled sleeper as today (so a day of old worktrees never fills the house). The read window grows from expiry + walk to expiry + walk + sleep window (research R3); older reports are still never read. Rows carry the label and branch the calculator's `Labeled` already gives rows of one agent.
- **Alternatives**: keep today's rule (no change to the data; the figure that walks home vanishes if a sibling is awake, and the house cannot show several sleepers, so "several agents in one house" is never drawn); one sleeper per worktree seen in the last day (a day of worktrees fills the house, so a cap is needed anyway). Recommendation is open to the developer (decision D2).
- **Drawing (superseded 2026-12-16 by the developer: "There's only ever one agent in a sleeping."; the map draws one figure per house, the first sleeping row in worktree-path order, with the tag `zZZ`)**: slots on a diagonal in worktree-path order (a row with no path first, as the farm slots), at most 3 drawn; the tag reads `zZZ` and, above 1, `zZZ xN` with the true count of sleeping rows. A guess on the board (G4), a cap of 3 because three 16-pixel figures fill a 1-tile opening.

### R13 Picard
- `PresenceRules.IsCenterOnly` rows are working at `colony-center` with `at_house` false, never sleeping; they stay so. Picard's house, like every house, is drawn from his agent file and has no sleeping row, so it keeps its roof (FR-018 test).
- **Finding (not changed here)**: the real map has no colony center place (only `SampleSheet` draws one), so `PresenceDrawing.PlaceEnd` returns null for `colony-center` and falls back to the house spot: today Picard's figure stands in front of his house. The spec says he is "always in the colony center". The board draws him at a plaza as the spec says. The colony center is a place for feature 006 or a later map change; asked of the developer as D4. US7 does not depend on it.

### R14 Agents with no presence rows (D3)
- `AgentDrawing.AgentPlaces` draws agents without presence rows standing at their house or building (the older 003 colony JSON; the sample colonies in tests). The real colony JSON always carries rows (feature 005's contributor), so this path serves tests and a missing contributor. Recommended: leave it, because a change would only change test colonies (see plan, the list of pins). If the developer says every agent with no live report is inside, it becomes a small rule in `AgentPlaces` (the same sleeping figure and open roof for an agent at its house) and the pins and candidates marked "D3 yes" in plan.md change as well.

### R15 Hover and tags
- The 004 amendment of 2026-12-16 (hover-only text) removes the permanent house label; `Hover.Name` today returns the agent name for a house and only farm figures hit-test as figures. US7 adds: sleepers hit-test as figures; house text "Name · asleep" or "Name · N asleep"; a sleeper's text "Name · branch · worktree" (as `FarmFigure`: generalise it to any figure whose row has a worktree path). The `zZZ` and `zZZ xN` tags are state tags (like `>>`, `*`, `?`) and are not hover text, so they always show; if 004's style guide classes them otherwise, the guide wins and this follows.

### R16 Enter and leave
- No animation: the figure is inside whenever the row is sleeping, and the walk row's end spot is where it is today (the house spot). A walk row that has ended is a sleeping row (R2), so the cutaway appears in the refresh where the walk ends and the roof returns in the refresh where the new report starts the walk out (the walk row starts at the house spot). Nothing in the data changes for this.

### R12 amended 2026-12-16: no sleeper beside an awake sibling (D2 withdrawn)
- **Decision (developer, 2026-12-16: "if at least one Hodor is awake, no Hodors should be sleeping.")**: while any row of an agent is awake, walking or waiting, the snapshot has no sleeping row for the agent's other worktrees. When all worktrees are home there is the one unlabelled sleeping row. `sleep_minutes` and the 60-minute window are withdrawn, and the read window is twice the expiry plus the walk (R3, `PresenceRules.ReadStart`).
- **SUPERSEDED 2026-12-16**: the recommended decision above (a sleeping row for each worktree whose walk home ended less than `sleep_minutes` ago while a sibling is awake or walking), its read-window growth, and the first alternative's drawback ("the figure that walks home vanishes if a sibling is awake") now is the wanted behavior.
- **Facts checked in code**: `PresenceCalculator.Snapshot` keeps `agentRows.Where(r => r.State != Sleeping || WentHomeWithin(...))` when any row is not Sleeping; dropping the `WentHomeWithin` term keeps only non-sleeping rows. A worktree walking home has state Walking (`PresenceRules`, walk reason Done or Expiry), so it is still drawn walking; the row turns Sleeping at walk end and is then dropped. So a walking-home figure still walks home and then vanishes into no row while a sibling is awake.
- **Effects**: `PresenceSettings.SleepMinutes`, `Sleep`, `DefaultSleepMinutes` and the `sleep_minutes` read go; `PresenceRules.ReadStart` loses `- settings.Sleep`; `WentHomeWithin` goes; a house is open only when every worktree of its agent is home (the one sleeping row), so the labelled-row case (several sleeping rows) no longer occurs in the data; the map's "first sleeping row in path order" rule stays as a harmless guard.
