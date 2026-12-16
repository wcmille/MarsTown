# Data Model: Agent Presence

Nothing new is stored. Everything below is derived at read time.

## AgentState (enum)

`Sleeping`, `Walking`, `Working`, `WaitingForDecision`. The 003 model owns the final list (spec assumption); this is the current one.

## Report kind to state

| Latest report kind | Live (age < expiry) | Expired, age < expiry + walk | Older |
|---|---|---|---|
| started, progress, bug_found, suggestion, finding, decision_request, and `decision` (any actor) | Working | Walking | Sleeping |
| question without `detail.request`, not yet answered | WaitingForDecision | Walking | Sleeping |
| question with `detail.request` (a typed request) | Working | Walking | Sleeping |
| narration, spec_status, answer, decision_acted, test_result, alien_closed, resolved | no effect (not presence kinds, as in 002's views and `ReportTemplate.PresenceKinds`) | | |
| done | Walking until report time + walk, then Sleeping | same | Sleeping |
| `answer` to a `question` of that agent (question leaves `v_open_questions`) | Working, since the answer | Walking | Sleeping |

No report: Sleeping at the house. Agent with no definition file: not placed; a warning from 003.

## PresenceRow

| Field | Meaning |
|---|---|
| `agent` | agent name |
| `worktree_path`, `branch` | key with `agent` (FR-010) |
| `state` | AgentState |
| `place` | 003's place id string (for example `construction-site:004-map-ui-shell`, `farm`) or null when at the house; the type is the part before the colon |
| `at_house` | true when sleeping or walking home ends there |
| `inside_building` | true when working or waiting at a building (004 draws the roof cutaway) |
| `walk` | when walking: `{from, to, started_at, ends_at}`; `to` is the house after `done` or expiry, and the place when an expired agent has just reported again |
| `since` | time the current state began |
| `live` | report age below expiry |
| `note` | for example "workplace type not on the map yet", "no spec for <feature>", "type not in this agent's Workplace list"; text from reports is never copied here |
| `label` | agent name, plus branch when the same agent has several rows |

Rows are ordered by agent name, then worktree path.

## PresenceSnapshot

`{ "at": <clock time>, "rows": [PresenceRow], "warnings": [string] }`, stable and ordered so comparisons are exact.

## PresenceAnswer

`{ "answer": "nobody" | "on it", "rows": [{ "agent", "worktree_path", "branch", "since", "last_report_at" }] }`, from live reports only; the same answer as 002's `on-feature` and `in-worktree` queries, with `since` added.

## State transitions

Sleeping -> Working (report) -> Waiting (question) -> Working (commander answer) -> Walking (done, or silence past expiry) -> Sleeping (walk time ends). A new report at any time returns the agent from Walking or Sleeping to Walking-from-house then Working: when an expired agent reports, it is shown walking from the house to the place, then working (US2.4; the walk to the place uses the same walk time).

## AnimationTable

`AgentState` -> `AnimationId`: Sleeping -> Sleeping, Walking -> Walking, Working -> Welding, WaitingForDecision -> StandingWithQuestionMark. One row per state, checked by a test.
