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

## Amendment 2026-12-16: sleepers (US7)

No new field. The map reads a row as a sleeper when `animation` is `sleeping` (state `Sleeping`, `at_house` true) and draws it inside the house; a row whose `animation` is anything else is drawn outside. What changes is which sleeping rows exist.

| Case (one agent) | Rows in the snapshot |
|---|---|
| No row awake or walking | one sleeping row, no worktree, label = agent name (as before) |
| At least one row awake or walking | the awake and walking rows, plus a sleeping row for each worktree whose walk home ended less than the sleeper window ago (`sleeping` since = the walk's end; labelled by branch as `Labeled` does for several rows) |
| A worktree whose walk ended at or after the window | no row (it is asleep, and the house is shown by the other rules) |
| Center-only agent (Picard) | one working row at the colony center, never a sleeping row |

- **Sleeper window**: `sleep_minutes` in the existing `settings` table, default 60 when absent; read like `walk_seconds` ([research.md](research.md) R4, R12). The read window of reports is now expiry + walk + sleeper window (R3).
- **When a sleeping row starts**: a report whose age reaches expiry + walk (a silent agent) or the report time + walk (`done`) is Sleeping from that moment, as before; it is kept for the window.
- **Order**: rows stay ordered by agent name, then worktree path; the map draws one sleeper per house, the first sleeping row of the agent in that path order (a row with no path first), with the tag `zZZ` (developer, 2026-12-16).
- **State transitions**: unchanged ([above](#state-transitions)). The only visible effect on the map is that Walking to Sleeping is the moment the figure goes in and the roof opens, and Sleeping to Walking (a new report) is the moment it comes out and the roof closes.
- **Drawing facts for the map (not stored)**: a house is open when at least one sleeping row belongs to its agent; the cutaway outline is part `cutaway`, the floor part `house_floor`, the figure parts `agent_lying`, `agent_head`, `agent_initial`, `agent_shadow` inside the house's footprint, the tag `state_tag` (`zZZ`).

### Amendment 2026-12-16 (later): no sleepers beside an awake sibling

The developer: "if at least one Hodor is awake, no Hodors should be sleeping." The table above is changed as follows; the rows it describes for several worktrees are SUPERSEDED.

| Case (one agent) | Rows in the snapshot |
|---|---|
| No row awake, walking or waiting | one sleeping row, no worktree, label = agent name (unchanged) |
| At least one row awake, walking or waiting | only the non-sleeping rows (working, waiting, and walking, including a figure walking home). No sleeping row for any worktree, however recently its walk ended |
| Center-only agent (Picard) | one working row at the colony center, never a sleeping row (unchanged) |

- SUPERSEDED 2026-12-16: the row "a sleeping row for each worktree whose walk home ended less than the sleeper window ago" and the row "A worktree whose walk ended at or after the window".
- **Sleeper window withdrawn**: no `sleep_minutes` setting (SUPERSEDED: "`sleep_minutes` in the existing `settings` table, default 60"); `PresenceSettings` is back to expiry and walk. The read window of reports is twice the expiry plus the walk (R3, `PresenceRules.ReadStart`; SUPERSEDED: expiry + walk + sleeper window).
- **A figure walking home** keeps its Walking row, which is not a sleeping row, so it is drawn walking to the door; in the refresh where the walk ends the row turns to Sleeping, is dropped because a sibling is awake, and the agent has no row for that worktree. It does not appear inside the house.
- **When the last awake sibling goes home** (its walk ends): every worktree row is then Sleeping, so the agent has the one unlabelled sleeping row and the house opens; `since` is the latest walk end.
- Order, state transitions and drawing facts stay as above.
