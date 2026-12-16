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
- `spec_status` records a spec's status as a status sync read it from the spec file, which stays the authority. It needs `feature` and `detail.status` (`Draft` or `Planned`); `detail.changed_by` and `detail.changed_at` are optional strings. It does not change who is on what.

A report expires when it is 30 minutes old or older (the one setting `settings.expiry_minutes`): an agent whose latest report is expired is no longer on anything.

Example:

```json
{"template_version":1,"actor":"agent","agent":"Hodor","kind":"started","feature":"002-colony-store","message":"building"}
```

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
| `--history` with `--agent`, `--worktree`, `--branch`, `--feature`, `--place-type`, `--since`, `--until` | events oldest first; filters combine with AND; `--since` is inclusive and `--until` exclusive; times in ISO 8601, UTC when no offset is given |

Every result is `{"status":"ok","query":...,"rows":[...],"skipped":[...]}`. `skipped` lists events written under a newer template version than the tool knows. Before the first report there is no database, and every query answers with no rows.

## Without the command

An agent that cannot run `marstown` can use any SQLite client on the database. The database applies the same rules, with the same messages, to a direct insert:

```sql
INSERT INTO events (worktree_path, branch, template_version, actor, agent, kind, feature, place_type, message, detail, report)
VALUES (:worktree_path, :branch, 1, :actor, :agent, :kind, :feature, :place_type, :message, :detail, :report_json);
```

The columns must repeat the values in `report`; `detail` is the JSON text of the object. The views `v_latest_per_agent`, `v_on_feature`, `v_in_worktree` and `v_spec_status` give the current picture, measured at the database's own clock.
