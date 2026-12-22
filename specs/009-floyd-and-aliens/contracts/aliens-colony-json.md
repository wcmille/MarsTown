# Contract: the `aliens` section of the colony JSON

Added through 003's contributor hook ([002 template-v2.md](../../002-colony-store/contracts/template-v2.md) section 9, item 3), as `CarolContributor` adds `trash_pile` ([010 trash-colony-json.md](../../010-carol-and-trash/contracts/trash-colony-json.md)). The scene (`MarsTown.Scene.ColonyReader`) reads it; a missing or malformed section means no alien site, never an error (004 FR-008). Keys are stable and ordered.

```json
{
  "aliens": {
    "count": 5,
    "open_wounded": 3,
    "stale": false,
    "hidden_sites": 0,
    "hidden_open_wounded": 0,
    "sites": [
      {
        "index": 0, "worktree": "C:/work/a-parser", "branch": "fix-parser", "floyd": "at_site",
        "count": 3, "open_wounded": 2, "stale": false,
        "shapes": [
          {"id": "41-0", "state": "open", "posture": "upright", "stale": false, "source": "floyd_report", "worktree": "C:/work/a-parser", "branch": "fix-parser", "slot": 0, "priority": "high"},
          {"id": "41-1", "state": "wounded", "posture": "tilted", "stale": false, "source": "floyd_report", "worktree": "C:/work/a-parser", "branch": "fix-parser", "slot": 1, "priority": "unknown"}
        ]
      },
      {"index": 1, "worktree": "C:/work/b-ticker", "branch": "fix-ticker", "floyd": "hunting", "count": 0, "open_wounded": 0, "stale": false, "shapes": []}
    ],
    "tracked_tests": ["MarsTown.Scene.Tests.FooTests.Bar"]
  },
  "objects": [ {"id": "alien:41-0", "kind": "alien", "place": "alien-attack-site", "label": "41-0"} ]
}
```

Amended 2026-12-16 (one attack site per Floyd): the single flat `floyd` and `shapes` keys of the first version are gone; they are inside each entry of `sites`. A site is one worktree path.

Rules:
- Top level: `count` is every alien of the listed and hidden sites (all states); `open_wounded` is their open and wounded total; `hidden_sites` and `hidden_open_wounded` describe the sites past the cap of 6 (0 when none).
- `sites` holds at most 6 entries (D10), ordered by worktree path (ordinal), `index` 0 to 5 in that order; the scene stands site `index` at tile (15, 8 + 5 x `index`) (ty is `Layout.AlienSiteFirstY` + 5 x `index`; 8 since 2026-12-16, was 6) in Watney coordinates. Equal input gives equal output. Only sites that are listed appear (data-model.md AlienSite: open or wounded aliens, or Floyd hunting or at the site, or dead and closed only until the next Start new day). (Amended 2026-12-18: tx is 3N + 3, 004 FR-030; the JSON is unchanged.)
- In each site: `floyd` is `home`, `hunting` or `at_site` (FloydState of that worktree path); `count` is every alien of the site; `open_wounded` is the exact number its label shows; `shapes` holds at most 12, in the order open, wounded, dead, closed (newest first inside each), with `slot` 0 to 11 left to right, back to front.
- `priority` (amended by 018) is `high`, `medium`, `low` or `unknown`, Floyd's triage of the alien's bug; every shape carries it, dead and closed ones too. A reader maps a missing or other word to `unknown`, so an older colony JSON reads as all unknown. Priority never changes the order, the count or which sites are listed.
- `posture` is `upright` (open), `tilted` (wounded), `flat` (dead) or `outline` (closed as lost); `stale` true draws the hatch over a failing-test alien while the game's latest run is unreadable.
- The section is written only when `sites` is not empty; otherwise the key is absent, so the empty colony JSON, and every approved golden image, stay as they are (research R15).
- One `alien` object per shape of every listed site, `place` `alien-attack-site` (003's registry names; `alien` is a registered kind, 003 does not derive it). The place stays the type for every site; the site is found through `sites`, so 003 needs no change.
- Every alien of every worktree is in the data; each shape carries its worktree and branch for the tooltip. The scene finds Floyd's site by matching his presence row's `worktree_path` (005 writes it) to a site's `worktree`, ignoring case.
- `tracked_tests` is `AlienColony.TrackedTests`, for debugging and for tests; the scene ignores it.

## Amendment 2026-12-16: hidden bodies (US6)

No new key. A dead alien whose fix is on main is simply not in its site's `shapes`; `count` and `open_wounded` do not change (dead aliens were never counted). A site left with no alien and no Floyd out is no longer in `sites`; with no site the `aliens` key is absent (R15).
