# Data Model: Watney Acts

No new tables. Everything is an existing 002 event with a documented `detail` shape, or a request/response of the `act` command.

## Actor attribution (A7)

| Actor | Allowed `agent` value |
|---|---|
| `commander` | `commander` |
| `watney` | `Watney` |
| `agent` | any name except `Watney` and `commander` |

Names compare case-insensitively. A mismatch rejects the `act report` call and records a refusal (action `report`, target the claimed agent name).

## Code change (request)

| Field | Type | Rule |
|---|---|---|
| `actor` | string | `commander`, `watney` or `agent` (the permission table decides what each may do) |
| `agent` | string | per the attribution table |
| `path` | string | relative to the caller's worktree; normalized; allowed by `CodePathPolicy` |
| `content` | string | new full file text, at most 256 KiB |
| `test` | string | name of the failing test that justifies it, non-blank |
| `behavior` | string | the named behavior, non-blank |

Decision order (first failure refuses, reason names it): attribution, permission table, path policy, solution present in the worktree (a `*.sln` at the worktree root), test-first record present, game's test run not green.

## Test-first record (a `progress` event)

`kind` = `progress`, same actor and worktree as the change, `detail`:

```json
{ "red": { "test": "Name of the failing test", "behavior": "the behavior", "reason": "why it failed" } }
```

Rules: all three keys non-blank strings; the event id is lower than the change's; `behavior` equals the change's `behavior` (ordinal, trimmed).

## Game test result (interface, feature 8 implements)

`IGameTestResults.Get(testName)` returns `Red`, `Green`, `Unreadable` or `NoResult`. `Green` refuses the change; the other three do not.

## Code change (response)

- Accepted: `{"status":"accepted","path":"src/X.cs","event_id":N}`. The file is written and left uncommitted. An event is recorded: kind `progress`, `detail.code_change = {path, test, behavior}`, actor as sent.
- Refused: `{"status":"refused","action":"code-change","target":"docs/x.md","reason":"..."}`. The file is unchanged. A refusal event is recorded (feature 3's recorder).

## Refusal event (feature 3's shape, used here)

Actor, action, target, reason, recorded as an event (kind `decision`, `detail.refused = {action, target, reason}`). It is the single record the ticker turns into "Watney declined".

## Watney line

A `narration` event: actor `watney`, agent `Watney`, `message` the text (at most 2,000 characters), optional `detail.for_event_id` (integer, the event it replaces on the ticker). Malformed lines are rejected by the 002 validator and nothing is stored.

## State transitions

None kept by this feature; each call is one decision and at most one file write and one event, derived afterward from the store.
