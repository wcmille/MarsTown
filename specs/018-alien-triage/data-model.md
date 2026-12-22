# Data model: Alien triage (018)

## Priority

| Value | Number in a report | JSON word | Size | Body color |
|---|---|---|---|---|
| High | 1 | `high` | 1.4 | today's color of the state |
| Medium | 2 | `medium` | 1.0 | today's color of the state |
| Low | 3 | `low` | 0.7 | today's color of the state |
| Unknown | none, or anything else | `unknown` | 1.0 | the one dark green (open, wounded, dead) |

Today's colors: open `5ee06a`, wounded `b6d84a`, dead `6e8f6a`; the closed outline, the red disc, the white cross and the stale hatch are the same for every priority. Hover text: "High (1)", "Medium (2)", "Low (3)", "Unknown".

## Where it lives

- **Report**: `detail.bugs[].priority`, optional, an integer 1, 2 or 3 (version 2 `bug_found`; read softly from version 1). Stored as part of the event; events stay append-only.
- **`Alien`** (`MarsTown.Aliens`): `Priority` (`AlienPriority`, default `Unknown`). Set when the alien is made from a bug; replaced when a later bug names the same test and gives a priority; never changed by a state change.
- **`AlienColony` JSON**: each alien has `"priority": "high|medium|low|unknown"`.
- **`AlienShape` / `aliens.sites[].shapes[]`**: `"priority"` as above, on every shape (including dead and closed ones).
- **`AlienShapeView`** (`MarsTown.Scene`): `Priority` string, `"unknown"` when the JSON has none or an unrecognised word.

## Rules

- Exactly one priority per alien; unknown is the start value (FR-001).
- Latest report that gives a priority wins; a report with none leaves it (FR-006).
- Priority does not change state, order, count, listing or retirement (FR-007).
- A failing-test alien has no Floyd report: unknown.

## State transitions

None added. The 009 states (open, wounded, dead, closed, stale) and their transitions are unchanged; priority is a property beside them.
