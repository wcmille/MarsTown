# Colony report template

How agents, Watney and the commander tell the colony store what they are doing, and how to ask it who is on what. This page and `marstown --help` are all an agent needs (spec 002, SC-006).

## The store

- One SQLite database per repository, shared by all its worktrees: `<git common directory>/marstown/colony.db`. It is local to the clone and never committed.
- Every report becomes an event. Events are append-only: nothing changes or deletes them.
- The store adds the worktree path and branch (from the current directory), the time and an event id. A report never sets them.
- Stored text is data. No tool runs it, follows it or feeds it back as an instruction.
- No network, no API key, no AI: the rules below are fixed.

## Report

One JSON object, `template_version` 1 or `template_version` 2, with only these fields:

| Field | Type | Required | Rule |
|---|---|---|---|
| `template_version` | integer | yes | an accepted version: 1 or 2. Version 2 adds kinds and `detail` rules (below) and keeps every version 1 rule |
| `actor` | string | yes | `commander`, `watney` or `agent` |
| `agent` | string | yes | the agent's name, 1 to 64 characters, not blank (Watney uses `Watney`) |
| `kind` | string | yes | `started`, `progress`, `done`, `question`, `bug_found`, `decision`, `narration`, `spec_status`; and, in version 2 only, `answer`, `decision_request`, `decision_acted`, `test_result`, `alien_closed`, `suggestion`, `finding`, `resolved` |
| `feature` | string | no | the spec folder, such as `002-colony-store`; 1 to 128 characters, not blank; not checked against the specs |
| `place_type` | string | no | the place type the report is for, such as `farm`; 1 to 64 characters, not blank; not checked against agent files |
| `message` | string | no | a note or line of text, at most 2000 characters |
| `detail` | object | no | free JSON object; kind `spec_status` needs keys, below |

A report is at most 65536 bytes of UTF-8 JSON. An unknown or repeated field, a wrong type or value and an unknown template version are rejected, and the reasons name the field.

Kinds:

- `started`, `progress`, `question`, `bug_found` and `decision` put the agent on its `feature` and in its worktree. `done` takes it off.
- `narration` is one of Watney's lines. It does not change who is on what.
- `spec_status` records a spec's status as a status sync read it from the spec file, which stays the authority. It needs `feature` and `detail.status` (`Draft` or `Planned`); `detail.changed_by` and `detail.changed_at` are optional strings. 003's status sync also writes `detail.from` (the status before) when it finds a change made outside the game; such a change is flagged for the developer's review. It does not change who is on what.

A report expires when it is 30 minutes old or older (the one setting `settings.expiry_minutes`): an agent whose latest report is expired is no longer on anything.

Example:

```json
{"template_version":1,"actor":"agent","agent":"Hodor","kind":"started","feature":"002-colony-store","message":"building"}
```

## Version 2

A report with `template_version` 2 may use the version 2 kinds, and its `detail` is checked as below. Version 1 reports are unchanged: a version 1 `bug_found`, `question`, `narration` or `decision` keeps a free `detail`. Keys not listed are allowed and stored as data. The JSON contract is `specs/002-colony-store/contracts/report-template-v2.schema.json`.

Detail of version 1 kinds:

- `bug_found`: `detail.count` (a whole number, 0 or more) and `detail.bugs`, an array of exactly that many objects, each with `detail.bugs[].id` (1 to 64 characters, unique in the report), `detail.bugs[].description` (at most 500 characters) and an optional `detail.bugs[].test` (1 to 256 characters) and an optional `detail.bugs[].priority`, Floyd's triage of the bug: the whole number 1 (high), 2 (medium) or 3 (low). A bug without it is unknown; any other value (0, 4, 1.5, text, true, null) is rejected. A later `bug_found` that names the test of an alien already fighting and gives a priority replaces that alien's priority (spec 018).
- `question`: optional `detail.request` (1 to 64 characters), a typed request such as `download`. A question with it is not a desk question.
- `narration`: optional `detail.replaces_event_id`, the id of an earlier event whose ticker line this narration replaces.

New kinds:

| Kind | Written by | Detail |
|---|---|---|
| `answer` | `commander`, `Commander` | `detail.question_id`: an open desk question (no `detail.request`, no answer yet). The answer text is `message` |
| `decision_request` | `agent`, Picard | `detail.subject_kind` (`merge`) and `detail.subject` (the branch, 1 to 256 characters) |
| `decision_acted` | `agent`, Picard | `detail.decision_id`: an `approve` or `reject` decision not acted on yet |
| `test_result` | an agent, or `commander` `MarsTown` | `detail.source` (`agent` or `game`), `detail.outcome` (`ok` or `unreadable`; `unreadable` needs `detail.results` empty), optional `detail.sol` (0 or more), `detail.results`: objects with `detail.results[].test` (1 to 256 characters), `detail.results[].result` (`red` or `green`) an optional `detail.results[].bug` (1 to 64 characters, only on `red`) and an optional `detail.results[].commit` (7 to 64 hex characters, only on `green`: the commit that holds the fix; a later `green` with `commit` gives it to a dead alien of that test that died without one) |
| `alien_closed` | `commander`, `MarsTown` | `detail.alien` (1 to 128 characters: internal alien id or bug id; matches open aliens in the same worktree first, then across worktrees) and `detail.reason` (`lost`) |
| `suggestion` | `agent`, Xavier | `detail.id` (1 to 64 characters) and `detail.title` (1 to 200 characters) |
| `finding` | `agent`, Scrooge | `detail.id`, `detail.title` and an optional `detail.needs_decision` (true or false) |
| `resolved` | any | `detail.ref` (1 to 64 characters): the `detail.id` it ends. One that names nothing open is stored and ignored |

A `decision` in version 2 has a shape, chosen by the first of these keys in its detail; a decision with none of them is accepted as in version 1:

1. `detail.refused` (a refusal, `watney` `Watney`): `detail.refused` is true; `detail.action`, `detail.actor` (who asked) and `detail.reason` are required, `detail.target` is optional.
2. `detail.choice` (the developer's choice, `commander` `Commander`): `approve`, `reject`, `defer` or `back_to_draft`. `approve`, `reject` and `defer` need `detail.request_id` (a `decision_request`); `back_to_draft` needs `detail.subject` (the spec folder). The reason goes in `message`.
3. `detail.type` (Carol): `carol_list` needs `detail.fingerprint` and `detail.items` (an array); `carol_approval` needs `detail.list_id` (above 0), `detail.remove_count` (0 or more) and `detail.overrides_rest_rule` (an array).
4. `detail.approval` (`download`): needs `detail.download_id`.
5. `detail.state` (something built or destroyed, `commander` `Commander`): `built` or `destroyed`; `detail.subject` is `house` or `facility`; `detail.agent` is required for a `house`; `detail.action` is `build-house`, `demolish-house`, `build-facility` or `demolish-facility`; `detail.result` is `done`.

First recorded wins: a second `answer` to a question, a second `approve` or `reject` for a request, and a second `decision_acted` for a decision are rejected as "already handled", also when two writers race. A `defer` is never blocked and does not close a request.

Conventions the store does not check (the features that read them define them): `progress` with `detail.red` (test, behavior, reason) or `detail.code_change` (path, test, behavior); `progress` by `MarsTown` at the `farm` with `detail.event` `new_day_ok` or `new_day_failed`, `detail.sol` and `detail.reason`; Carol's `started` and `done` with `detail.type` `carol_sweep` and `detail.list_id`, and on `done` `detail.removed` and `detail.failed`; any agent report with `detail.file` (a path relative to the repository, at most 512 characters, no `..`, `:` or leading `/`: the farm plot an unnamed helper stands on) or `detail.agent_id` (1 to 64 letters, digits, `_` or `-`: one run of an unnamed helper, sent by the hook for a subagent with no definition file; spec 017); an agent's `progress` on its `feature` with `detail.tasks_done` (a whole number, 0 or more: the ticked tasks in its own `tasks.md`), which the colony shows as tentative floors (`tasks_tentative_done`) while that report is live and ahead of the merged `tasks.md`, which stays definitive.

Reserved agent names, not agents: `Commander` (the developer acting through the game), `Watney` (the game's voice), `StatusSync` (the status sync) and `MarsTown` (the game's own automatic work). Place types in reports use the registry names, for example `farm`, `colony-center` or `review-office`.

Presence: `answer`, `decision_acted`, `test_result`, `alien_closed` and `resolved` are not an agent at a place, and the presence views skip them. `suggestion`, `finding` and `decision_request` count like `progress`.

## Command

```text
marstown report --json '<report>'     or the report on standard input
marstown query <query>
marstown --help
```

From Windows PowerShell 5.1, pipe the report on standard input (`$report | marstown report`): it removes the double quotes inside a `--json` argument. A byte-order mark before the piped text is ignored.

Output is one JSON document on standard output. Exit codes: 0 stored or answered, 1 report rejected, 2 tool error (no git repository found, the database locked or not a database, bad arguments).

Stored: `{"status":"stored","event_id":12,"recorded_at":"2026-12-16T10:00:00.000Z"}`. Rejected: `{"status":"rejected","reasons":[{"field":"agent","message":"required field 'agent' is missing"}]}`. Error: `{"status":"error","message":"no git repository found"}`.

Queries, exactly one per call:

| Query | Answer |
|---|---|
| `--on-feature <feature>` | is anyone on this feature: `answer` is `on it` or `nobody`; rows name `agent`, `worktree_path`, `branch`, `feature`, `last_report_at` |
| `--in-worktree <path>` | is anyone in this worktree, as above |
| `--view agents-now` | the latest event of each agent |
| `--view on-feature` | everyone on any feature |
| `--view in-worktree` | everyone in any worktree |
| `--view spec-status [--status Draft\|Planned]` | the latest recorded status of each spec: which specs are Planned |
| `--view open-questions` | desk questions with no answer |
| `--view pending-decisions` | decision requests with no approve or reject; `deferred` when the latest choice was a defer |
| `--view decisions` | every developer choice, with `actionable` and `acted_on` |
| `--view pending-actions` | approve and reject choices not acted on yet |
| `--view subject-state` | the latest state of each house and the facility (`subject`, `subject_agent`, `state`) |
| `--history` with `--agent`, `--worktree`, `--branch`, `--feature`, `--place-type`, `--kind`, `--since`, `--until` | events oldest first; filters combine with AND; `--since` is inclusive and `--until` exclusive; times in ISO 8601, UTC when no offset is given |

Every result is `{"status":"ok","query":...,"rows":[...],"skipped":[...]}`. `skipped` lists events written under a newer template version than the tool knows. Before the first report there is no database, and every query answers with no rows.

## Without the command

An agent that cannot run `marstown` can use any SQLite client on the database. The database applies the same rules, with the same messages, to a direct insert:

```sql
INSERT INTO events (worktree_path, branch, template_version, actor, agent, kind, feature, place_type, message, detail, report)
VALUES (:worktree_path, :branch, 1, :actor, :agent, :kind, :feature, :place_type, :message, :detail, :report_json);
```

The columns must repeat the values in `report`; `detail` is the JSON text of the object. The views `v_latest_per_agent`, `v_on_feature`, `v_in_worktree` and `v_spec_status` give the current picture, measured at the database's own clock.
