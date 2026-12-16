# Contract: `MarsTown.Aliens` library

Headless; no UI types. Names are the ones the tests use.

```text
StoreEventReader.Read(ColonyStore store)            -> IReadOnlyList<EventRow>   (history, oldest first, newer template versions skipped)
AlienProjector.Project(IEnumerable<EventRow> rows)  -> AlienColony                (pure fold; same rows give the same result)
AlienSiteLayout.Build(AlienColony colony)           -> AlienSiteView              (at most 12 shapes plus the count label)
LostAlienCloser.Close(ColonyStore store)            -> IReadOnlyList<string>      (ids closed; appends one alien_closed event each)
```

- `Close` is called by feature 8's Start new day sequence after it records the test results (as a `test_result` event, agent `MarsTown`); it writes `alien_closed` events with actor `commander` and agent `MarsTown`. It closes only open aliens from a Floyd report with no test, and appends nothing when there are none. It is allowed for the commander only (the caller checks the permission table of feature 3).
- The library never starts Floyd, runs tests, commits, merges or pushes.
- A store that cannot be read gives an empty `AlienColony`, never an exception shown to the player.
