# Data Model: Colony Center Desk

The desk has no tables of its own. It reads and writes the 002 store and the spec files.

## Report kinds used (template v2, see [002 contracts/template-v2.md](../002-colony-store/contracts/template-v2.md))

| Kind | Actor | Required detail | Meaning |
|---|---|---|---|
| `question` (v1) | agent | none (text in `message`) | an agent asks the developer; its event id is the question id |
| `answer` | commander (agent `Commander`) | `question_id` | the answer in `message`; closes the question |
| `decision_request` | agent (Picard) | `subject_kind` = `merge`, `subject` (branch name) | creates a pending merge item |
| `decision` (shape 2) | commander (agent `Commander`) | `choice` in `approve`, `reject`, `defer`, `back_to_draft`; `request_id` for merge choices; `subject` for `back_to_draft` (spec directory name) | the commander's choice; `message` carries an optional reason. A `decision` with `detail.refused` is 003's refusal, not a choice |
| `decision_acted` | agent (Picard) | `decision_id` | Picard reports he acted on it |
| `spec_status` (v1) | commander | `status` | written by Mark Planned and back to Draft |

## Derived views (added to the store)

- `v_open_questions`: `question` events (without `detail.request`, which marks a typed request such as Belle's download request) with no `answer` event referencing them. Columns: id, agent, message, recorded_at, feature.
- `v_pending_decisions`: `decision_request` events (subject_kind merge) with no `decision` of choice approve or reject. Column `deferred` = true when the latest decision for it is `defer`.
- `v_decisions`: every `decision` event with `acted_on` (a `decision_acted` event references it) and `actionable` (false for `defer` and `back_to_draft`; true for approve and reject).
- `v_pending_actions`: `v_decisions` where `actionable` and not `acted_on` (Picard's work list).

## Desk objects (in code, not stored)

- **BeaconKind**: name, label, `List(context)`.
- **BeaconItem**: ref (what an action names), subject, raised_by, raised_at (nullable), deferred, text, note (nullable).
- **DeskAction**: name (the permission table row), actor, arguments, `confirmed`.
- **ActionResult**: `status` one of `done`, `unchanged` (already in that state), `refused` (permission; Watney declining), `rejected` (invalid: missing spec, no status line, already handled), `needs_confirmation`; `reason`; `ticker` line text.

## State transitions

- Spec: Draft to Planned (commander, confirmed); Planned to Draft (commander, confirmed). Planned to Planned: `unchanged`.
- Question: open to answered (commander only), never reopened.
- Merge item: pending to approved or rejected (once; first wins); pending to deferred (stays on the beacon; may later be approved or rejected); approved or rejected to acted on (Picard).

## Amendment (2026-12-16): place of a beacon

- **BeaconKind** gains `place`: the id of the place its beacon floats over (`review-office`, `audit-office`, `data-core`); default `data-core`. Code only, not stored.
- Kinds: `draft-spec`, `question`, `merge` and Carol's `carol` at `data-core`; `xavier-suggestion` at `review-office`; `scrooge-finding` at `audit-office` (014).
- Desk JSON: each `desk.beacons[]` entry gains `"place"`. Nothing else in the data changes; no table, no event, no stored state.
- **BeaconItem** unchanged. The map's beacon state (focus, hover, open kind) is the game's view state, never stored (FR-010).
