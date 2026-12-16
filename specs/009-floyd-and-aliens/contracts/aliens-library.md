# Contract: `MarsTown.Aliens` library

Headless; no UI types, no MonoGame. References `MarsTown.Store` and `MarsTown.Colony` only (never `MarsTown.Farm`, `MarsTown.Scene` or `MarsTown.Game`). Names are the ones the tests use.

```text
StoreEventReader.Read(ColonyStore store)            -> IReadOnlyList<EventRow>   (history, oldest first; Floyd's started and done, every bug_found, test_result and alien_closed; newer template versions skipped)
AlienProjector.Project(IEnumerable<EventRow> rows)  -> AlienColony                (pure fold; same rows give the same result)
AlienSiteLayout.Build(AlienColony colony)           -> AlienSitesView             (at most 6 sites, each at most 12 shapes plus its count label, and the hidden-site totals; see aliens-colony-json.md; amended 2026-12-16)
AlienSiteLayout.SiteIndex                            site k -> tile (15, 5k) is the scene's (Layout.AlienSiteTile(k)); the library gives only the index
AlienContributor(ColonyStore store) : IColonyContributor                           (top-level `aliens` key and `alien` objects; reads only)
new LostAlienCloser(ColonyStore store, IClock clock).Close()  -> IReadOnlyList<string>   (ids closed; appends one alien_closed event each)
```

- `LostAlienCloser.Close()` has no store argument; the store is its constructor argument, so it fits feature 8's port `ILostAlienCloser.Close()` ([008 ports.md](../../008-farm-and-sols/contracts/ports.md)). 008's `NewDay` calls it after recording the test results as a `test_result` event (agent `MarsTown`). It writes `alien_closed` events with actor `commander` and agent `MarsTown` (template v2 5). It closes only open aliens from a Floyd report that have no test, were reported before the call, and have no matching result in the game's latest run; it appends nothing when there are none, and a second call closes nothing more. The permission check (`start-new-day`, commander only) is `NewDay`'s, already done before the call.
- Amended 2026-12-16 (one site per Floyd): `AlienProjector` groups aliens and the hunt state by worktree path (ignoring case) into `AlienColony.Sites`; `AlienColony.FloydOf(path)` replaces the single `Floyd`. `LostAlienCloser` is unchanged: it already acts on the store's own worktree only (FR-022). `TrackedTests` and `StaleWorktrees` are unchanged.
- `AlienColony.TrackedTests` is the set of test names of aliens that are open-with-test, wounded or stale. Feature 8's port `ITrackedTests.TrackedTests()` returns it (adapter below).
- The adapters live in `MarsTown.Farm/Adapters` (008 T037): `LostAlienCloserAdapter : ILostAlienCloser` and `TrackedTestsAdapter : ITrackedTests`, each a few lines over `MarsTown.Aliens`. This is the only reference from Farm to Aliens. (Alternative if the developer prefers: the same two classes in `MarsTown.Game`; research R7, decision D8.)
- The library never starts Floyd, runs tests, commits, merges or pushes (FR-013; a reflection test over its referenced types).
- A store that cannot be read gives an empty `AlienColony`, never an exception shown to the player; a contributor that throws becomes the `contributor-failed` warning (003).
- Event text (descriptions, test names) is data: shown as text, never parsed as a template, path or command.
