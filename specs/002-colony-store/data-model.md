# Data Model: Colony Store

## Report (input, JSON, template version 1)

Template version 2 (kinds, detail rules, decision shapes and views) is defined in [contracts/template-v2.md](contracts/template-v2.md) and [contracts/report-template-v2.schema.json](contracts/report-template-v2.schema.json); this page keeps the version 1 base it extends.

| Field | Type | Required | Rule |
|---|---|---|---|
| `template_version` | integer | yes | must be in `template_versions` (currently 1) |
| `actor` | string | yes | `commander`, `watney` or `agent` |
| `agent` | string | yes | 1-64 chars, non-blank (agent name, for example `Hodor`; Watney uses `Watney`) |
| `kind` | string | yes | `started`, `progress`, `done`, `question`, `bug_found`, `decision`, `narration`, `spec_status` |
| `feature` | string | no | spec directory name such as `002-colony-store` (not checked against specs) |
| `place_type` | string | no | the place type the report is for (for example `farm`); 1-64 chars, non-blank when present; not checked against agent files or the place registry |
| `message` | string | no | note or line of text, max 2,000 chars; data only |
| `detail` | object | no | free JSON object; required keys per kind below |

Total report size limit: 64 KiB. Unknown top-level fields are rejected (keeps the template fixed).

Detail rules by kind:
- `spec_status`: `feature` required; `detail.status` is `Draft` or `Planned`; optional `detail.changed_by`, `detail.changed_at`.
- all other kinds, `bug_found` and `question` included: no required detail and no required `message`; only the common fields apply. Feature 9 will define alien detail fields for `bug_found` in a template v2.

## Event (stored row, table `events`)

| Column | Type | Notes |
|---|---|---|
| `id` | integer, autoincrement | event id; defines order |
| `recorded_at` | text UTC ISO 8601 ms | set by the store at insert |
| `worktree_path` | text, not null | absolute, normalized |
| `branch` | text, not null | `(detached)` when detached |
| `template_version` | integer, not null | FK to `template_versions` |
| `actor` | text, not null | CHECK in set |
| `agent` | text, not null | CHECK non-blank, length |
| `kind` | text, not null | CHECK in set |
| `feature` | text, null | |
| `place_type` | text, null | CHECK non-blank and length when present |
| `message` | text, null | |
| `detail` | text, null | CHECK `json_valid` and object |
| `report` | text, not null | the original report JSON, CHECK `json_valid`, length |

Triggers: BEFORE INSERT cross-checks that the columns match the `report` JSON and that per-kind rules hold (with `RAISE(ABORT, <message>)`), and refuses an `id` that already exists (INSERT OR REPLACE would otherwise delete the old row without firing the delete trigger); AFTER INSERT refuses an explicit `id` below a stored one, so ids keep the recorded order; BEFORE UPDATE and BEFORE DELETE always abort.

## Supporting tables

- `template_versions(version integer primary key)`: row 1.
- `settings(key text primary key, value text)`: `expiry_minutes` = 30.

## Views (the current picture)

- `v_latest_per_agent`: one row per agent, its latest event.
- `v_latest_per_agent_feature`: latest presence event per (agent, feature) where feature is not null. Presence kinds are `started`, `progress`, `question`, `bug_found`, `decision` and `done` (the state transitions below); `narration` and `spec_status` neither put an agent on nor take it off.
- `v_latest_per_agent_worktree`: latest presence event per (agent, worktree_path).
- `v_on_feature`: rows of `v_latest_per_agent_feature` whose kind is not `done` and within expiry.
- `v_in_worktree`: rows of `v_latest_per_agent_worktree` whose kind is not `done` and within expiry.
- `v_spec_status`: latest `spec_status` event per feature (status, changed_by, changed_at, worktree).

## State transitions

An agent on a feature: no event -> (started/progress/question/bug_found/decision) on -> `done` off; on -> silent past expiry off (derived at query time, nothing is written).
