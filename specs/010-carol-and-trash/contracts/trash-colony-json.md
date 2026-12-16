# Contract: trash section of the colony JSON

Keys are stable and ordered. The section is part of the colony JSON of feature 3 (model version in that document). Example (list awaiting approval, three items, one working agent):

```json
{
  "trash": {
    "count": 3,
    "pile_size": 3,
    "cap": 12,
    "list_state": "awaiting_approval",
    "items": [
      {"kind": "worktree", "name": "agent-a1", "branch": "agent-a1", "class": "remove", "reason": "merged, clean", "overridden": false, "will_not_sweep": false},
      {"kind": "branch", "name": "old-x", "branch": null, "class": "ask", "reason": "2 commits not in main: abc1234 fix", "overridden": false, "will_not_sweep": true},
      {"kind": "branch", "name": "old-y", "branch": null, "class": "remove", "reason": "merged", "overridden": false, "will_not_sweep": false}
    ]
  },
  "beacons": [
    {"kind": "carol_list", "place": "colony center", "state": "awaiting_approval", "remove_count": 2,
     "waiting_for": [], "approvable": true, "rest_rule_overrides": []}
  ],
  "ticker": ["Carol's list is waiting: 2 items to remove"]
}
```

Rules:
- Empty trash: `count` 0, `pile_size` 0, `items` empty; no pile and no label are drawn.
- Before any list: `list_state` `none`, each item `class` `not_yet_listed`, `reason` empty or the unsafe fact, and no beacon.
- `count` is exact; `pile_size` is `min(count, 12)`.
- `beacons` has the `carol_list` entry only when the state shows a beacon (data-model.md).
- `ticker` lines are the ones in data-model.md, in time order, as data strings.
- Draw model (UI project): `TrashScene` returns the primitives `pile(size)`, `label(text)`, `beacon(shape, outline, label)` and `item_line(text)`, where each item line begins `[remove]`, `[keep]`, `[ask]` or `[not yet listed]`.
