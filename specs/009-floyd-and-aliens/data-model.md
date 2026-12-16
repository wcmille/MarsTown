# Data Model: Floyd and Aliens

## Stored: template version 2 kinds (built in 002; this feature adds none)

See [contracts/report-template-v2.md](contracts/report-template-v2.md) for the exact rules.

| Kind | Who writes | Meaning |
|---|---|---|
| `started` (Floyd) | Floyd | a hunt starts (no new fields) |
| `bug_found` (v2) | Floyd | `detail.count` N and `detail.bugs` (N entries: `id`, `description`, optional `test`) |
| `test_result` (v2) | an agent, or the game's Start new day (008, actor `commander`, agent `MarsTown`) | a batch of red or green results, or an unreadable run |
| `alien_closed` (v2) | this feature's `LostAlienCloser` at Start new day (actor `commander`, agent `MarsTown`) | an open alien closed as lost |
| `done` (Floyd) | Floyd | the hunt ends, Floyd goes home |

## Derived: EventRow

One stored event read back: `Id`, `RecordedAt`, `WorktreePath`, `Branch`, `TemplateVersion`, `Actor`, `Agent`, `Kind`, `Feature`, `Message`, `Detail` (parsed JSON). Rows with a template version newer than the library knows are skipped.

## Derived: Alien

| Field | Notes |
|---|---|
| `Id` | `<event id>-<index>` for a Floyd bug, `<event id>-t<index>` for a failing-test alien (A3) |
| `WorktreePath`, `Branch` | the key; aliens never cross worktrees |
| `Source` | `FloydReport` or `FailingTest` |
| `BugId`, `Description` | from Floyd's report (null for a failing-test alien) |
| `Test` | test name; null until known |
| `State` | `Open`, `Wounded`, `Dead`, `ClosedLost` |
| `Previous` | id of the dead alien this one follows (a test failing again), else null |
| `Stale` | true for a failing-test alien while the game's latest run is unreadable |
| `History` | list of `AlienEvent` (`State`, `EventId`, `RecordedAt`), oldest first |

### State transitions

```text
(new from Floyd report)  -> Open
(new from red test)      -> Wounded
Open    --red on its test, or red naming its bug id--> Wounded
Wounded --green on its test--> Dead
Open    --green--> Open (no change, A4)
Open without test --alien_closed--> ClosedLost (only an open alien)
Dead    --test red again--> a NEW alien (Previous = the dead one); the dead one stays
```

Wounded stays wounded on a repeated red. Dead and ClosedLost never change.

## Derived: FloydState

`Home`, `Hunting`, `AtSite`.

- Home: no Floyd event yet; after `done`; after a report of 0; after no alien from his reports is open or wounded.
- Hunting: his `started` while Home. A `started` while already Hunting or AtSite is ignored (one hunt at a time).
- AtSite: a report of N > 0 while any alien from his reports is open or wounded.

## Derived: AlienColony

`Aliens` (all, ordered by first event), `Floyd` (FloydState), `OpenWoundedCount` (the label number), `TestsStale` per worktree key (the game's latest run unreadable and no readable game run since), `TrackedTests` (test names of active aliens, for the game's recording).

## Derived: AlienSiteLayout

`Shapes` (at most 12: `AlienId`, `State`, `Posture` upright/tilted/flat/outline, `Stale`, `WorktreePath`, `Branch`, `Slot` 0-11) and `CountLabel` (the exact `OpenWoundedCount`, shown whenever at least one shape is drawn). Order: open, wounded, dead, closed; inside each, newest first; slots left to right, back to front.

## Derived: AlienSiteView (the colony JSON section)

`Floyd` (`home`, `hunting`, `at_site`), `Count`, `OpenWounded`, `Stale`, `Shapes` (the layout above) and `TrackedTests`; written as the `aliens` key of the colony JSON by `AlienContributor` ([contracts/aliens-colony-json.md](contracts/aliens-colony-json.md)). Absent when there is no alien and Floyd is home. The scene's `ColonyView` reads it as `AlienSiteView` and draws the site, the shapes and the label; it never changes it.

## What is not modeled here

Floyd's position and animation come from 005's presence row (place `alien-attack-site`), not from `FloydState`; `FloydState` only chooses the site's posture and label (research R10).
