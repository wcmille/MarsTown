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
  - An agent whose definition lists only the colony center is always `working` there (R5).
- **Rationale**: Matches US1.2, US2, US3, FR-005, FR-016.

## R3 Which events are read
- **Decision**: Only events recorded within expiry + walk before now, through the 002 history query (`--since`). Older reports mean asleep, so nothing earlier can change the picture.
- **Rationale**: Bounds the read on a store of tens of thousands of events. The answer's start time uses one extra filtered history read (P3).

## R4 Walking time setting
- **Decision**: Read `walk_seconds` from 002's `settings` table; default 10 when absent. No schema change in this feature.
- **Rationale**: Spec says same settings place as expiry; avoids editing 002's schema. PROPOSAL P2 below.

## R5 Identifying Picard
- **Decision**: An agent whose `Workplace:` list is exactly the colony center never expires and stays there. Reports naming a different place for such an agent are ignored for place.
- **Rationale**: Spec FR-006 without hard-coding a name.
- **Alternatives**: match the name "Picard" (simpler, brittle).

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
