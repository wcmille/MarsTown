# Contract: trash section of the colony JSON

Reconciled (2026-12-16) with feature 003's colony JSON ([003 colony-json.md](../../003-colony-model/contracts/colony-json.md), the authority) and feature 006's desk beacons. 003 owns the top-level `trash` array (`[{kind, name, reason}]`); this feature adds keys to each item and adds two sections through 003's contributor hook ([002 template-v2.md](../../002-colony-store/contracts/template-v2.md) section 9): `trash_pile` (the pile summary) and one entry in `desk.beacons[]` (006's beacon shape). There is no `ticker` array in the colony JSON: the ticker is built by feature 004 from events, and this feature supplies its line templates as data-model.md describes (004 template rows for `decision` with `detail.type` `carol_list` or `carol_approval`, and `started` and `done` with `detail.type` `carol_sweep`).

Keys are stable and ordered. Example (list awaiting approval, three items):

```json
{
  "trash": [
    {"kind": "branch", "name": "old-x", "reason": "unmerged", "branch": null, "class": "ask", "class_reason": "2 commits not in main: abc1234 fix; def5678 more", "overridden": false, "will_not_sweep": true},
    {"kind": "branch", "name": "old-y", "reason": "merged", "branch": null, "class": "remove", "class_reason": "merged, clean", "overridden": false, "will_not_sweep": false},
    {"kind": "worktree", "name": "agent-a1", "reason": "merged", "branch": "agent-a1", "class": "remove", "class_reason": "merged, clean", "overridden": false, "will_not_sweep": false}
  ],
  "trash_pile": {"count": 3, "pile_size": 3, "cap": 12, "list_state": "awaiting_approval"},
  "desk": {"nothing_waiting": false, "notes": [], "beacons": [
    {"kind": "carol-list", "label": "Carol's list", "count": 2, "items": [
       {"ref": "123:worktree:agent-a1", "subject": "agent-a1", "raised_by": "Carol", "raised_at": "2026-12-16T10:00:00.000Z", "deferred": false, "text": "merged, clean", "note": null},
       {"ref": "123:branch:old-y", "subject": "old-y", "raised_by": "Carol", "raised_at": "2026-12-16T10:00:00.000Z", "deferred": false, "text": "merged, clean", "note": null}],
     "place": "colony-center", "state": "awaiting_approval", "remove_count": 2, "waiting_for": [], "approvable": true, "rest_rule_overrides": []}
  ]}
}
```

Rules:
- `kind`, `name` and `reason` of each item are 003's keys; `reason` is 003's short code: `path-missing`, `merged`, `unmerged` or `detached`. 003 orders the items by kind, then name. This feature adds `branch`, `class`, `class_reason` (the text shown in the item line), `overridden` and `will_not_sweep` through `SetTrashField`, and `trash_pile` as a top-level key.
- Item definition: research R2, written once in 003's `TrashRules` (refined 2026-12-16): a worktree and its own branch are ONE item (kind `worktree`, `branch` names the branch); a branch with no worktree is a `branch` item; the main worktree and the default branch are not items.
- Empty trash: `trash` is an empty array, `trash_pile.count` 0 and `pile_size` 0; no pile and no label are drawn.
- Before any list: `list_state` `none`, each item `class` `not_yet_listed`, `class_reason` empty or the unsafe fact, and no beacon.
- `count` is exact; `pile_size` is `min(count, 12)`.
- The `carol-list` beacon (hyphenated kind, as 006's registry has it; the event `detail.type` stays `carol_list`) is in `desk.beacons[]` only when the state shows a beacon (data-model.md). It is 006's beacon (`CarolBeaconKind` registered in 006's `BeaconRegistry`): one item per item to remove (`ref` is `<list id>:<kind>:<name>`), so `count` equals `remove_count`; this feature's keys follow `items` through 006's `IBeaconKind.Fields`. `place` is the registry name `colony-center`.
- Draw model (UI project): `TrashScene` returns the primitives `pile(size)`, `label(text)`, `beacon(shape, outline, label)` and `item_line(text)`, where each item line begins `[remove]`, `[keep]`, `[ask]` or `[not yet listed]`.
