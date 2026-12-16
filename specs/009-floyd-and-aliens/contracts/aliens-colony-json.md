# Contract: the `aliens` section of the colony JSON

Added through 003's contributor hook ([002 template-v2.md](../../002-colony-store/contracts/template-v2.md) section 9, item 3), as `CarolContributor` adds `trash_pile` ([010 trash-colony-json.md](../../010-carol-and-trash/contracts/trash-colony-json.md)). The scene (`MarsTown.Scene.ColonyReader`) reads it; a missing or malformed section means no alien site, never an error (004 FR-008). Keys are stable and ordered.

```json
{
  "aliens": {
    "floyd": "at_site",
    "count": 5,
    "open_wounded": 3,
    "stale": false,
    "shapes": [
      {"id": "41-0", "state": "open", "posture": "upright", "stale": false, "source": "floyd_report", "worktree": "C:/repo", "branch": "main", "slot": 0},
      {"id": "41-1", "state": "wounded", "posture": "tilted", "stale": false, "source": "floyd_report", "worktree": "C:/repo", "branch": "main", "slot": 1}
    ],
    "tracked_tests": ["MarsTown.Scene.Tests.FooTests.Bar"]
  },
  "objects": [ {"id": "alien:41-0", "kind": "alien", "place": "alien-attack-site", "label": "41-0"} ]
}
```

Rules:
- `floyd` is `home`, `hunting` or `at_site` (data-model.md FloydState).
- `count` is every alien in the data (all states); `open_wounded` is the exact number the label shows; `shapes` holds at most 12, in the order open, wounded, dead, closed (newest first inside each), with `slot` 0 to 11 left to right, back to front.
- `posture` is `upright` (open), `tilted` (wounded), `flat` (dead) or `outline` (closed as lost); `stale` true draws the hatch over a failing-test alien while the game's latest run is unreadable.
- The section is written only when `count` is greater than 0 or `floyd` is `hunting` or `at_site`; otherwise the key is absent, so the empty colony JSON, and every approved golden image, stay as they are (research R15).
- One `alien` object per shape, `place` `alien-attack-site` (003's registry names; `alien` is a registered kind, 003 does not derive it).
- Every alien of every worktree is in the data; each shape carries its worktree and branch for the tooltip.
- `tracked_tests` is `AlienColony.TrackedTests`, for debugging and for tests; the scene ignores it.
