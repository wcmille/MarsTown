# Data Model: Carol and Trash

Nothing is stored by the game except events in the colony store (feature 2). Everything else is derived on each request.

## TrashItem (derived from git)

| Field | Type | Rule |
|---|---|---|
| `kind` | `worktree` or `branch` | research R2 |
| `name` | string | worktree folder name, or branch name |
| `branch` | string or null | the branch of a worktree (null when detached or for kind `branch`) |
| `head` | string | commit sha of the head |
| `merged` | bool | head is an ancestor of `main` |
| `unmerged_commits` | list of `"<short sha> <subject>"` | commits in the item not in `main` (data only) |
| `dirty_files` | list of strings | `git status --porcelain` paths; empty for kind `branch` |
| `locked` | string or null | lock reason, if locked |
| `in_use_by` | string or null | working agent whose latest report names the worktree path |

Order: kind `worktree` before `branch`, then by name, ordinal.

## Classification (derived)

`class` is `remove`, `keep`, `ask` or `not_yet_listed`; `reason` is text (keep: why; ask: what would be lost). Rule (research R5): start from Carol's class for `(kind, name)` in the current list; if the item is locked or in use, class is `keep`; else if unmerged or dirty, `ask` with the commits or files; else Carol's class stands. No list entry gives `not_yet_listed`, plus `will_not_sweep` (bool) and the reason when unsafe. `overridden` is true when the guard changed Carol's class.

## Carol's list (event, `decision`, agent `Carol`)

See contracts/carol-events.md. Fields: `list_id` (the event id), `made_at` (the event time), `fingerprint`, `items` (each `kind`, `name`, `class`, `reason`).

## List state (derived)

| State | When |
|---|---|
| `none` | no list event, or trash is empty |
| `awaiting_approval` | latest list has no approval, no sweep, and its fingerprint matches the repo |
| `stale` | as above but the fingerprint differs |
| `approved` | an approval event for the latest list and no sweep `started` |
| `sweeping` | `started` sweep event for the latest list and no `done` |
| `swept` | `done` sweep event for the latest list (the repo decides what remains) |

A new list event always becomes the latest list and restarts the states. Approval events for older lists are ignored.

Transitions: `none -> awaiting_approval` (Carol lists) `-> approved` (developer approves; refused if state is `stale`) `-> sweeping` (Carol starts) `-> swept` (Carol reports done). `awaiting_approval <-> stale` follows the repo.

## Beacon (derived, at the colony center)

| Field | Rule |
|---|---|
| `kind` | `carol-list` (hyphenated, 006's beacon registry; the event `detail.type` is `carol_list`) |
| `state` | `awaiting_approval`, `stale`, `approved_waiting`, `approved_ready`, `sweeping`; absent when state is `none` or `swept`, or when the list has no remove items |
| `remove_count` | effective remove items still in the repo |
| `waiting_for` | names of working agents (state `approved_waiting`); empty otherwise |
| `approvable` | true only in `awaiting_approval` |
| `rest_rule_overrides` | item names for the confirmation, empty if none (research R8) |

`approved_waiting` when approved and at least one agent is working; `approved_ready` when approved and nobody is working.

## Pile (derived)

`count` is the exact number of items (while `sweeping`, the items already gone from git that the list marked remove are included, research R6). `pile_size` is `min(count, 12)`. `count` 0 gives no pile and no label.

## Approval event and sweep events

See contracts/carol-events.md. A sweep `done` event has `removed` (names actually removed) and `failed` (name and reason); the game takes the real state from git, and uses `failed` only for the ticker.

## Ticker lines (derived, in order)

Carol's list waiting; developer approved; Carol waiting for `<names>`; sweep finished with the removed count; each failure `"Carol could not remove <name>: <reason>"`; refused approval `"Watney declines: <actor> may not approve Carol's list"`. Text from events is data only.
