# Contract: `marstown act` actions added by feature 7

Same conventions as 003: JSON in (`--json <text>` or standard input), one JSON document out, exit 0 accepted, 1 refused or rejected, 2 tool error. The worktree is the caller's current directory.

## `marstown act report`

Input: a report of template v1 plus `actor` (see 002 contract). The call is checked for attribution, then stored through `ColonyStore.Report`.

- Stored: `{"status":"stored","event_id":123,"recorded_at":"..."}`.
- Rejected by the template: the 002 `rejected` output; nothing is stored.
- Attribution mismatch (for example actor `watney`, agent `Hodor`): `{"status":"refused","action":"report","target":"Hodor","reason":"actor watney may report only as Watney"}`; nothing is stored except the refusal event.

A Watney line is `{"template_version":1,"actor":"watney","agent":"Watney","kind":"narration","message":"...","detail":{"replaces_event_id":42}}`.

## `marstown act code-change`

Input and output: see [data-model.md](../data-model.md) (Code change). Example refusal reasons, matched by tests as text that names the cause: `a failing test must be recorded first`, `path is not allowed`, `no solution to run tests against`, `the game's own test run shows the test passing`, `actor not allowed`.

## Permission rows (003's table, kebab-case)

`report`: allowed for every actor, then the attribution rule of data-model.md applies. `code-change`: this plan leaves who may call it to the permission table; the proposal is `watney` and `commander` yes, `agent` no (agents edit code in their own sessions, not through the game). The developer decides; until then the table row is the single place to change it.

## Unchanged and absent

- The developer-only actions (`mark-planned`, `start-new-day`, `approve-merge`, `demolish-house`) are 003 and 006 to 011 actions; Watney's attempts are refused by the permission table and shown as Watney declining.
- There is no `launch`, `commit`, `merge` or `push` action. An unknown action returns `{"status":"error","message":"unknown action"}` with exit 2 and records nothing.
- `marstown act --help` lists the actions and which actors may use each.
