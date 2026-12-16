# Contract: Carol's events in the colony store

All are ordinary template v1 reports (feature 2). Place type is `trash-area` (003's registry name; Carol's `Workplace:` line may spell it `trash area`, the parser joins the words) (the workplace type in Carol's definition file; the exact words are copied from that file by the plan's first task, not invented). `feature` is not set. Event text is data only.

## 1. Carol's list

`marstown report`, actor `agent`, agent `Carol`, kind `decision`:

```json
{
  "template_version": 1, "actor": "agent", "agent": "Carol", "kind": "decision",
  "place_type": "trash-area",
  "message": "list ready",
  "detail": {
    "type": "carol_list",
    "fingerprint": "<sha-256 hex of the sorted kind|name|head lines>",
    "items": [
      {"kind": "worktree", "name": "agent-a1", "class": "remove", "reason": "merged, clean"},
      {"kind": "branch", "name": "old-x", "class": "ask", "reason": "2 commits not in main: abc1234 ..."}
    ]
  }
}
```

`class` is `remove`, `keep` or `ask`. The list id is the event id.

## 2. The developer's approval

Written by the game: actor `commander`, agent `Commander` (reserved name, [002 template-v2.md](../../002-colony-store/contracts/template-v2.md) section 5), kind `decision`, place type `trash-area`; the `detail` is shape 3 of 4.10 there (`type` first key):

```json
{"detail": {"type": "carol_approval", "list_id": 123, "remove_count": 3, "overrides_rest_rule": ["agent-a1"]}}
```

`overrides_rest_rule` is empty when no 48-hour item applies. Only this event is written; nothing in the repository changes.

## 3. Carol's sweep

Start: agent `Carol`, kind `started`, `detail: {"type": "carol_sweep", "list_id": 123}`.
Finish: agent `Carol`, kind `done`, `detail: {"type": "carol_sweep", "list_id": 123, "removed": ["agent-a1"], "failed": [{"name": "old-x", "reason": "..."}]}`. `removed` and `failed` may be empty arrays.

## Library interface (headless)

- `TrashSection Build(string repoPath, ColonyStore store, IClock clock)` returns the section in contracts/trash-colony-json.md.
- `ApprovalResult Approve(string repoPath, ColonyStore store, string actor, long listId, bool confirmedRestOverride)`: results `recorded`, `needs_confirmation` (with the names), `refused` (actor, with Watney-declining text), `stale`, `not_awaiting`.
- No method deletes, commits, merges or pushes.
