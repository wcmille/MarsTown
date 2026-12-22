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
| `WorktreePath`, `Branch` | the key; aliens never cross worktrees. The alien's site is the one of its `WorktreePath` (compared ignoring case); the branch only labels (amended 2026-12-16) |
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
Open    --green with commit, on its test--> Dead (no red was reported, A4)
Open    --green without commit--> Open (no change, A4)
(new from Floyd report whose test has an orphan green) -> Open, then Dead at once
Open without test --alien_closed--> ClosedLost (only an open alien)
Dead    --test red again--> a NEW alien (Previous = the dead one); the dead one stays
```

An orphan green is a green with a `commit` that arrives while its worktree and branch have no alien of its test (or bug) in any state. The first later `bug_found` of the same worktree and branch that names that test takes it: its new alien is Open then Dead (both at the `bug_found` event), with that commit. It is used once; a red of the test voids it.

Wounded stays wounded on a repeated red. Dead and ClosedLost never change.

## Derived: FloydState

`Home`, `Hunting`, `AtSite`, kept per worktree path (one Floyd is one worktree path, as 005 tells several Hodors apart; amended 2026-12-16).

- All of the following is per worktree path: a `started` in W1 does not make W2's Floyd hunt.
- Home: no Floyd event yet; after `done`; after a report of 0; after no alien from his reports is open or wounded.
- Hunting: his `started` while Home. A `started` while already Hunting or AtSite is ignored (one hunt at a time).
- AtSite: a report of N > 0 while any alien from his reports is open or wounded.

## Derived: AlienColony

`Aliens` (all, ordered by first event), `Sites` (the listed sites, see AlienSite), `FloydOf(path)` (FloydState of one worktree path; replaces the single `Floyd`), `OpenWoundedCount` (open and wounded of every site), `TestsStale` per worktree key (the game's latest run unreadable and no readable game run since), `TrackedTests` (test names of active aliens, for the game's recording).

## Derived: AlienSite (new, 2026-12-16)

One per worktree path that is listed: `WorktreePath`, `Branch` (the branch of its latest event, a label), `Floyd` (FloydState of the path), `Aliens` (the aliens of the path, ordered by first event) and `Index`. Listed while the path has an open or wounded alien or its Floyd is `Hunting` or `AtSite`; a path with no open or wounded alien and Floyd `Home` is not listed: it is retired at once (D11, amended 2026-12-22 by the developer; it was "after the next game test run"). `Index` is the 0-based rank of the listed sites in worktree path order (ordinal); the scene puts site `Index` at tile (15, 5 x `Index`). A retired site's dead and closed aliens stay in `AlienColony.Aliens` and in the history.

## Derived: AlienSiteLayout

Built per site: `Shapes` (at most 12: `AlienId`, `State`, `Posture` upright/tilted/flat/outline, `Stale`, `WorktreePath`, `Branch`, `Slot` 0-11) and `CountLabel` (the exact open and wounded count of that site, shown whenever at least one of its shapes is drawn). Order inside a site: open, wounded, dead, closed; inside each, newest first; slots left to right, back to front. `Build` keeps the first 6 sites (`MaxSites`, D10) and gives `HiddenSites` and `HiddenOpenWounded` for the rest. (Before the amendment `Build` made one list of shapes for the whole colony.)

## Derived: AlienSiteView (the colony JSON section)

`Count`, `OpenWounded`, `Stale`, `Sites` (each: `Index`, worktree, branch, `Floyd` as `home`, `hunting` or `at_site`, its own count, open and wounded count and `Shapes`), `HiddenSites`, `HiddenOpenWounded` and `TrackedTests`; written as the `aliens` key of the colony JSON by `AlienContributor` ([contracts/aliens-colony-json.md](contracts/aliens-colony-json.md)). Absent when there is no site. The scene's `ColonyView` reads it as `AlienSiteView` and draws the site, the shapes and the label; it never changes it.

## What is not modeled here

Floyd's position and animation come from 005's presence row (place `alien-attack-site`, one row per worktree path), not from `FloydState`; the scene finds his site by the row's worktree path (research R10, R17). `FloydState` only chooses the site's posture and label.

## Amendment 2026-12-16: the fix commit (US6, R18)

`Alien` gains `FixCommit` (string or null): the `commit` of the green `test_result` result that moved it to dead (from wounded, or from open), or of the orphan green that settled it; or, for a dead alien that has none, the `commit` of a later green result for its test in its worktree while it is that test's most recent alien there (set once, no state or history change); null for any other state and while no green has named a commit. It is written in the alien's JSON as `fix_commit` (null when absent). `AlienProjector.Project(rows, landed)` takes an optional set of commits known to be on main: dead aliens whose `FixCommit` is in it stay in `AlienColony.Aliens` but are left out of the aliens that `AlienSites.List` groups, so they have no shape and take no slot; a worktree left with no alien and no hunting or at-site Floyd is not listed (same rule as D11 for a path with no aliens). Port: `IMainHistory.OnMain(IReadOnlyCollection<string> commits)` returns the commits that are ancestors of main, or null when main cannot be read (null and an exception both mean none). Open, wounded, closed and stale aliens are never filtered.

## Amendment 2026-12-22: a hunt in a gone worktree is over

`AlienProjector.Project(rows, landed, worktreeExists)` takes an optional test of whether a worktree folder is still there (the game passes `Directory.Exists`; null treats every worktree as there). A Floyd who is `Hunting` in a worktree that is gone is `Home`: his `started` came, his `done` never did (the agent was stopped before its stop hook ran), and the worktree was removed since. His site has no alien, so it is not listed. A Floyd `AtSite`, and any open or wounded alien, is unchanged. Found when five such hunts (events 505 to 509) drew five empty sites out of eight.
