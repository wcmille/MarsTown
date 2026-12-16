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
  - kind `question`, no later commander `decision` for that agent: `waiting`, at the place;
  - any other kind (started, progress, decision, bug_found, narration, spec_status): `working` at the place.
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

- **P1 (question and answer link)**: "Waiting for a decision" starts with a `question` report and ends with a later `decision` event whose actor is `commander` and whose `agent` field names the asking agent. Feature 006 should write answers that way. Recommendation: accept; if 006 chooses differently, only the rule in `PresenceCalculator` changes.
- **P2 (walking time storage)**: `walk_seconds` row in the existing `settings` table, default 10, absent by default. Recommendation: accept (no change to 002).
- **P3 (the "since when" time)**: the time of the agent's latest `started` report for that feature or worktree, else its first report in the window. Recommendation: accept.
- **P4 (UI waits)**: placeholder drawing and golden-image tasks wait for an approved mockup of agents asleep and at work (Picard note 4). No download is needed: MonoGame is cached.
- **P5 (who owns "current place")**: 003's agent "current place" calls the `PresenceCalculator` of this feature, so presence logic lives once. If 003 is built first with its own simple version, it is replaced by a call here. Recommendation: accept.
- **P6 (test location)**: see R6. Recommendation: accept now, move the harness to a shared project in a later refactor (Wright).
