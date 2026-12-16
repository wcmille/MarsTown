# Contract: trash section of the colony JSON

Reconciled (2026-12-16) with feature 003's colony JSON ([003 colony-json.md](../../003-colony-model/contracts/colony-json.md), the authority) and feature 006's desk beacons. 003 owns the top-level `trash` array (`[{kind, name, reason}]`); this feature adds keys to each item and adds two sections through 003's contributor hook ([002 template-v2.md](../../002-colony-store/contracts/template-v2.md) section 9): `trash_pile` (the pile summary) and one entry in `desk.beacons[]` (006's beacon shape). There is no `ticker` array in the colony JSON: the ticker is built by feature 004 from events, and this feature supplies its line templates as data-model.md describes (004 template rows for `decision` with `detail.type` `carol_list` or `carol_approval`, and `started` and `done` with `detail.type` `carol_sweep`).

Keys are stable and ordered. Example (list awaiting approval, three items):

```json
{
  "trash": [
    {"kind": "worktree", "name": "agent-a1", "reason": "merged, clean", "branch": "agent-a1", "class": "remove", "class_reason": "merged, clean", "overridden": false, "will_not_sweep": false},
    {"kind": "branch", "name": "old-x", "reason": "2 commits not in main: abc1234 fix", "branch": null, "class": "ask", "class_reason": "2 commits not in main: abc1234 fix", "overridden": false, "will_not_sweep": true},
    {"kind": "branch", "name": "old-y", "reason": "merged", "branch": null, "class": "remove", "class_reason": "merged", "overridden": false, "will_not_sweep": false}
  ],
  "trash_pile": {"count": 3, "pile_size": 3, "cap": 12, "list_state": "awaiting_approval"},
  "desk": {"beacons": [
    {"kind": "carol-list", "label": "Carol's list", "count": 2, "items": [], "place": "colony-center", "state": "awaiting_approval", "remove_count": 2,
     "waiting_for": [], "approvable": true, "rest_rule_overrides": []}
  ]}
}
```

Rules:
- `kind`, `name` and `reason` of each item are 003's keys and keep 003's meaning (`reason` is 003's short reason it counts as trash). This feature adds `branch`, `class`, `class_reason` (the text shown in the item line), `overridden` and `will_not_sweep`.
- Item definition: 003 R5 counts a worktree and its branch as separate items and says feature 10 may refine it. This feature refines it: a worktree and its own branch are ONE item (kind `worktree`, `branch` names the branch); a branch with no worktree is a `branch` item. 003's count follows once this feature is built (003 reads the refined list from `TrashItems`).
- Empty trash: `trash` is an empty array, `trash_pile.count` 0 and `pile_size` 0; no pile and no label are drawn.
- Before any list: `list_state` `none`, each item `class` `not_yet_listed`, `class_reason` empty or the unsafe fact, and no beacon.
- `count` is exact; `pile_size` is `min(count, 12)`.
- The `carol-list` beacon (hyphenated kind, as 006's registry has it; the event `detail.type` stays `carol_list`) is in `desk.beacons[]` only when the state shows a beacon (data-model.md). `place` is the registry name `colony-center`.
- Draw model (UI project): `TrashScene` returns the primitives `pile(size)`, `label(text)`, `beacon(shape, outline, label)` and `item_line(text)`, where each item line begins `[remove]`, `[keep]`, `[ask]` or `[not yet listed]`.
