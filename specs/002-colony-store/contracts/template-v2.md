# Contract: report template version 2 (the one consolidated v2)

This is the only definition of template version 2. Features 004, 006, 007, 008, 009, 010, 011 and 014 each proposed pieces of it; their private proposals are replaced by a pointer to this file. It is additive: every version 1 report and row stays valid. It is built once, by the block "Template v2 (after T036)" at the end of [tasks.md](../tasks.md), not by the feature tasks that asked for it.

The version-1 contract files ([report-template-v1.schema.json](report-template-v1.schema.json), [marstown-cli.md](marstown-cli.md), [sql-contract.md](sql-contract.md)) stay as they are until that block runs; then they are extended as written here.

## 1. Rules that do not change

- Unknown top-level fields are still rejected. No new top-level field is added: everything new is a new `kind` or a key inside `detail`.
- Common fields (`template_version`, `actor`, `agent`, `kind`, `feature`, `place_type`, `message`, `detail`), the 2,000-character `message` limit, the 64 KiB report limit, append-only events, and the "store does not enforce permissions" rule (002 A5) all stay.
- Rules are enforced twice, as in v1: the C# `ReportValidator` (friendly messages) and BEFORE INSERT triggers (direct insert). A table-driven test proves they agree.
- Text from reports is data only (FR-014).
- Nothing is ever deleted by the game (developer rule, 2026-12-16). "Demolished" is a recorded state, never a delete (see section 5, `state` events). The store has no delete path anyway.

## 2. Versioning

- `template_versions` gets row 2. `template_version` 1 and 2 are both accepted.
- A kind or detail rule marked "v2 only" is rejected in a version 1 report with a message that says it needs `template_version` 2.
- Version 1 `bug_found` (no detail) stays valid and is ignored by the alien projection (009).
- A reader that knows only version 1 lists version 2 rows under `skipped` (002 R5), as for any newer version.
- There will be no separate v2 per feature. The next change after this is template version 3.

## 3. Kinds

Version 1 kinds stay: `started`, `progress`, `done`, `question`, `bug_found`, `decision`, `narration`, `spec_status`.

New kinds (v2 only), eight in all:

| Kind | Asked by | Written by (actor, agent) | Purpose |
|---|---|---|---|
| `answer` | 006 | `commander`, `Commander` | the developer answers a `question` |
| `decision_request` | 006 | `agent`, Picard | Picard asks for a merge decision |
| `decision_acted` | 006 | `agent`, Picard | Picard reports he acted on a decision |
| `test_result` | 009 | `agent`, any; or `commander`, `MarsTown` (the game's run) | a batch of red and green results |
| `alien_closed` | 009 | `commander`, `MarsTown` | an open alien closed as lost |
| `suggestion` | 014 | `agent`, Xavier | an improvement suggestion |
| `finding` | 014 | `agent`, Scrooge | an inconsistency found |
| `resolved` | 014 | any actor | ends a `suggestion` or `finding` |

No other new kinds. These were looked at and not added: `test_red` (007: `progress` with `detail.red` is enough), `state_change` (011: `decision` with `detail.state`), `refusal` (004: `decision` with `detail.refused`), `carol_list` (010: `decision` with `detail.type`), `house_built` and `house_demolished` (011). `decision_acted`, `alien_closed` and `resolved` all "close" something and could be one kind later; they are kept separate now because each has its own checks and its asker's tests already assume the name.

## 4. Detail shapes by kind

All keys not listed in a shape are allowed and ignored (data). "Required" means the report is rejected naming the key.

### 4.1 `bug_found` (v2; asked by 009)

`detail` required: `count` (whole number, 0 or more) and `bugs` (array of exactly `count` entries; `[]` when 0). Each bug: `id` (1-64 chars, non-blank, unique in the report), `description` (string, at most 500 chars), optional `test` (1-256 chars, non-blank), optional `priority` (amended by 018: the whole number 1 high, 2 medium or 3 low; missing means unknown; any other value, such as 0, 4, 1.5, text, a boolean or null, is rejected naming `detail.bugs[i].priority`). Version 1 `bug_found` keeps "no detail required"; its `priority` is read softly. No new template version: old reports stay valid and read as unknown.

### 4.2 `test_result` (v2 only; asked by 009)

`detail`: `source` (`agent` or `game`, the writer's claim), `outcome` (`ok` or `unreadable`; `unreadable` requires `results` to be `[]`), optional `sol` (whole number, 0 or more), `results` (array; each `test` 1-256 chars non-blank, `result` `red` or `green`, optional `bug` 1-64 chars and only with `red`, optional `commit` 7-64 hex chars and only with `green`: the commit that holds the fix, amended by 009 US6).

### 4.3 `alien_closed` (v2 only; asked by 009)

`detail`: `alien` (1-128 chars, non-blank, the alien id) and `reason` (must be `lost`). Written with actor `commander`, agent `MarsTown` (009 said `Colony`; changed to the one game name).

### 4.4 `question` (v1 kind, v2 detail; asked by 006 and 011)

No required detail. Optional `detail.request` (string, 1-64): a typed request such as Belle's `download`. A question with `detail.request` is NOT a developer question: it never appears in `v_open_questions` or in the desk's question beacon (it has its own beacon, for example `download-approval`). A question without `detail.request` is a desk question, and its event id is the question id.

### 4.5 `answer` (v2 only; asked by 006)

`detail` required: `question_id` (integer, the id of a `question` event without `detail.request`). The answer text is `message`. First recorded wins: a trigger aborts with "already handled" when the question is not a `question` event or already has an `answer`.

### 4.6 `decision_request` (v2 only; asked by 006)

`detail` required: `subject_kind` (`merge`) and `subject` (the branch name, 1-256 chars). Creates a pending merge item.

### 4.7 `decision_acted` (v2 only; asked by 006)

`detail` required: `decision_id` (integer, the id of an actionable `decision` of shape 5.2, that is `approve` or `reject`). First recorded wins ("already handled" when not actionable or already acted on).

### 4.8 `suggestion`, `finding`, `resolved` (v2 only; asked by 014)

- `suggestion`: `detail.id` (string 1-64) and `detail.title` (string 1-200) required.
- `finding`: `id`, `title` required; optional `needs_decision` (boolean, default false).
- `resolved`: `detail.ref` (string 1-64, the `id` it ends) required. A `resolved` that names no open item is stored and ignored by readers. An item is the same item when the agent and `id` match; the first event's title stays.
- `place_type` is optional on all three.

### 4.9 `narration` (v1 kind, v2 detail; asked by 004, used by 003, 007)

Optional `detail.replaces_event_id` (integer greater than 0, lower than the event's own id, naming an existing event): the ticker line this narration replaces (004 FR-010). Trigger: aborts when the id does not name an earlier event. A narration without it is its own ticker line. 007's `detail.for_event_id` is the same thing under an earlier name and is replaced by `replaces_event_id`; 004's draft idea of a top-level `replaces_event_id` field is not used (no new top-level fields).

### 4.10 `decision` (v1 kind, v2 detail; asked by 003, 006, 007, 010, 011)

`decision` carries several shapes. A reader picks the shape by the first of these keys present in `detail`, in this order. A `decision` whose `detail` has none of them is still accepted (version 1 behavior).

| Order | Key | Shape | Written by | Required keys |
|---|---|---|---|---|
| 1 | `refused` | refusal: the game declined an action (003, reused by 007, 010, 011) | `watney`, `Watney` | `refused` (true), `action`, `actor` (who asked), `reason`; optional `target`. `feature` goes in the common field when the action names one |
| 2 | `choice` | developer choice (006) | `commander`, `Commander` | `choice` in `approve`, `reject`, `defer`, `back_to_draft`; `request_id` (integer, a `decision_request`) for the three merge choices; `subject` (spec directory name) for `back_to_draft`. `message` carries an optional reason |
| 3 | `type` | Carol's list and the developer's approval (010) | `agent` `Carol`; `commander` `Commander` | `type` in `carol_list` (with `fingerprint` and `items`) or `carol_approval` (with `list_id`, `remove_count`, `overrides_rest_rule`); other keys as in 010 contracts/carol-events.md |
| 4 | `approval` | download approval (011) | `commander`, `Commander` | `approval` (`download`) and `download_id` |
| 5 | `state` | state event: something was built or destroyed (011) | `commander`, `Commander` | `state` in `built`, `destroyed`; `subject` in `house`, `facility`; `agent` (the house's agent name, required when `subject` is `house`); `action` (`build-house`, `demolish-house`, `build-facility`, `demolish-facility`); `result` (`done`) |

Notes:
- First-wins applies only to shape 2 with `choice` `approve` or `reject`: a trigger aborts with "already handled" when `request_id` is not a `decision_request` or already has an approve or reject. `defer` and `back_to_draft` are never blocked. A defer does not close a request.
- The key `subject` means a different thing in shape 2 (`back_to_draft`: spec name), shape 5 (`house` or `facility`) and in `decision_request` (branch). That is allowed because the shape is chosen first; readers must not read `subject` without the shape.
- 011 refusals are shape 1 (003's refusal path writes them). 011's earlier `detail.result: "refused"` is not used.
- The 007 refusal that used a nested `detail.refused = {action, target, reason}` object is replaced by the flat shape 1.

### 4.11 Conventions on `progress`, `started`, `done` (documented, not checked by the store)

These stay free-form for the store. The documents that read them name them, and `docs/colony-report-template.md` lists them under "Conventions":

- `progress` with `detail.red = {test, behavior, reason}` (007, test-first record) and `detail.code_change = {path, test, behavior}` (007, accepted change).
- `progress` by agent `MarsTown`, `place_type` `farm`, with `detail.event` `new_day_ok` or `new_day_failed`, `detail.sol`, `detail.reason` (008).
- `started` and `done` by Carol with `detail.type` `carol_sweep`, `list_id`, and on `done` `removed` and `failed` (010).
- `spec_status` is unchanged from version 1 (`detail.status` `Draft` or `Planned`, optional `changed_by`, `changed_at`). 003's status sync adds `detail.from`, the status before a change made outside the game (an ignored, allowed key; accepted 2026-12-16).

## 5. Names, actors and place types

### Reserved agent names

Compared case-insensitively. They are not agents and must have no house, no warning and no presence row in the colony (feature 003 owes this; see section 9).

| Name | Meaning | Used by |
|---|---|---|
| `Commander` | the developer acting through the game (Mark Planned, answers, merge choices, approvals, build and demolish) | 003, 006, 010, 011 (011 used `Developer`; 010 used lowercase) |
| `Watney` | the game's voice: narration, refusals | 003, 004, 007 |
| `StatusSync` | the status sync tool (actor `watney`) | 003 |
| `MarsTown` | the game's own automatic work: Start new day outcome, the game's test results, closing lost aliens (actor `commander`, because the developer pressed the button) | 008, 009 (009 used `Colony`) |

Actor and agent rule (007 A7, widened): actor `commander` may use agent `Commander` or `MarsTown`; actor `watney` only `Watney` or `StatusSync`; actor `agent` any other name.

### Place type names in reports

`place_type` in a report is the registry name of feature 003 (lowercase, hyphenated): `construction-site`, `colony-center`, `farm`, `alien-attack-site`, `research-facility`, `trash-area`, `house`, `data-core`, `architecture-place`, and from 014 `audit-office` and `review-office`. The store still does not check the value (A12). Readers normalize before comparing (lowercase; spaces and underscores become hyphens), as 003's `Workplace:` parser does, so `trash area` still matches, but writers use the hyphenated name.

## 6. Settings

`settings(key, value)`: `expiry_minutes` (30, from v1). Optional `walk_seconds` (005; absent means 10; no row is inserted by the schema). No other setting.

## 7. Views and query

The v1 views stay. Added (all derived, nothing stored):

- `v_open_questions`: `question` events without `detail.request` and with no `answer` referencing them (id, agent, message, recorded_at, feature).
- `v_pending_decisions`: `decision_request` events with no approve or reject `decision`; column `deferred` is true when the latest decision for it is `defer`.
- `v_decisions`: every shape-2 `decision` with `acted_on` (a `decision_acted` references it) and `actionable` (true for approve and reject).
- `v_pending_actions`: `v_decisions` where `actionable` and not `acted_on`.
- `v_subject_state`: the latest shape-5 `decision` per (`subject`, `agent`), with `state`. Readers hide a house or the facility whose latest state is `destroyed`; building again writes a newer `built` event that supersedes it. Files stay on disk.

Existing presence views (`v_latest_per_agent`, `v_latest_per_agent_feature`, `v_on_feature`, `v_in_worktree`) skip these kinds, which are not "an agent is at a place": `answer`, `decision_acted`, `test_result`, `alien_closed`, `resolved`. They count all others, `suggestion`, `finding` and `decision_request` included (the writer is working). Rows whose agent is a reserved name stay in the views; the colony model ignores them (section 9).

`marstown query` gains `--view open-questions | pending-decisions | decisions | pending-actions | subject-state` and a history filter `--kind <kind>`. Rows from the new views follow the same `{"status":"ok","query":...,"rows":[...],"skipped":[...]}` shape. Every event row includes its `detail` object, `kind`, `message`, `actor`, `agent`, `feature`, `place_type`, `recorded_at`, `id`. `marstown --help` and `docs/colony-report-template.md` list every kind, shape and convention (SC-006).

## 8. Where each request ended up

| From | Asked for | Result here |
|---|---|---|
| 004 P4 | `replaces_event_id` | `narration` `detail.replaces_event_id` (4.9) |
| 006 P1 | `answer`, `decision_request`, `decision`, `decision_acted` | `answer`, `decision_request`, `decision_acted` new; `decision` is a v1 kind with the shape 2 detail (4.5-4.7, 4.10); views as 006, plus the `detail.request` exclusion |
| 007 R4 | `test_red` kind (declined by 007) | not added; `progress` `detail.red` (4.11) |
| 007 R7 | `detail.for_event_id` | renamed `replaces_event_id` |
| 008 R5 | none (template v1 only) | kept; `progress` convention (4.11); reserved agent `MarsTown` |
| 009 R2, R3 | `bug_found` detail, `test_result`, `alien_closed`, view skips | as 009, agent `MarsTown` instead of `Colony` |
| 010 R1 | none (template v1 only) | kept; shapes 3 (4.10), conventions (4.11) |
| 011 R15 | state events, `--kind` and `--detail-key` filter, `v_state` | shape 5, `v_subject_state`, `--kind` filter; `--detail-key` not added |
| 014 R3 | `suggestion`, `finding`, `resolved` | as 014 (4.8) |
| 018 R1, R2 | optional `bugs[].priority` (1 to 3) | as 018 (4.1), no new version, no schema bump |
| 003 | none | refusal shape 1, `spec_status` and `narration` unchanged |

## 9. Owed to feature 003 (not store changes)

Feature 003 is the earlier feature, so these are asks of it; they are written here so that its builder sees them. None changes a 003 requirement.

1. Reserved names (section 5): no `agent-unknown` warning, no house and no place for them.
2. A registrable permission table (names are kebab-case, as 003's): rows `mark-planned`, `start-new-day`, `approve-merge`, `demolish-house`, `say`, `sync-status` (003) plus `back-to-draft`, `ask-question`, `answer-question`, `reject-merge`, `defer-merge` (006), `report`, `code-change` (007), `approve-carol-list` (010), `build-house`, `build-facility`, `demolish-facility`, `approve-download` (011). The `act` payload names the feature as `feature`.
3. A colony-JSON contributor hook, used by 006 (`desk`), 005 (`agents[].presence`), 010 (`trash_pile`, extra trash item fields), 011 (facility place state), 014 (`places[].findings`) and 009 (alien map objects). The registry names and the `kinds` of the model are 003's.
4. An optional `IActionGate` consulted before the permission table (013).
5. House derivation hides a house whose latest `v_subject_state` is `destroyed`; the facility place shows locked when its latest state is `destroyed` (011).
6. The registry adds `audit-office` and `review-office` (014) beside the nine types it has.

## 10. Test mapping

Each rule above has a failing test first in the block "Template v2 (after T036)" of [tasks.md](../tasks.md). The features that asked for pieces (006 T003-T007, 009 T003-T008, 014 T003-T006) keep only their own scenario and library tests and depend on that block.
