# Data Model: Map, UI Shell and Watney's Data Core

The scene keeps no state between builds (FR-001). All types are immutable records in `MarsTown.Scene`.

## Scene

- `Scene`: `Width`, `Height` (1280 x 720 for goldens), ordered `Primitive[]` (painter's order, back to front), `Banner` (text for empty or error-like states, else null).
- `Primitive` (base): `ObjectId` (stable, for example `feature:004`, `house:Hodor`, `datacore`), `Kind` (a map-object kind name from the colony JSON), `Layer`.
  - `PolygonPrimitive`: points (screen pixels), `Fill` (solid, outline-only, hatch), `Color`, `OutlineColor`, `Dashed`.
  - `LinePrimitive`: two points, `Color`, `Dashed`, `Faint`.
  - `TextPrimitive`: text, position, integer scale, `Color`.

## Map object kinds drawn in this feature

The kind list is 003's registry (`ObjectKinds`: `building`, `house`, `agent`, `alien`, `trash-item`, `greenhouse`, `beacon`, `colony-center`, `data-core`), hyphenated. This feature draws `building` (its parts are floor_solid, floor_outline, floor_line, roof, the progress bar, a stale mark and a cutaway), `house`, `data-core`, `agent` and `colony-center`. The progress bar, stale mark and cutaway are parts of drawings, not map-object kinds. A kind in the list with no drawing yields a gray box with the kind name and a failing test (spec Edge Cases). Kinds other features draw (alien, trash item, greenhouse, beacon) form an allow-list in `SampleSheet.cs`; the completeness test (SC-004, task T032) fails by name for any kind in the model's list that is neither drawn here nor on the allow-list.

## Geometry constants (Layout)

- Tile: 64 x 32 px (2:1 isometric). Floor height: 12 px. Placeholder height: 1 floor. Floor cap: 30 (FR-003). Building footprint: 2 x 2 tiles; house footprint 1 x 1.
- Grid placement: data core at tile (0, 0). Buildings in colony order, 4 per row, starting at tile (3, 0), 3-tile pitch. Houses in a row at tile y = -3, pitch 2. Screen origin offsets are fixed constants so the same colony gives the same pixels.
- Floors: `solidFloors = min(done, 30)`, `outlineFloors = min(done + remaining, 30) - solidFloors`; no tasks gives 0 solid, 0 outline, placeholder height 1. The true task count appears in the label ("004 name - 40 tasks"). The progress bar width is `progress * barWidth`, with the percent text `round(progress * 100)`; the scene never computes progress from counts (FR-004).

## TickerLine

`Source` (`commander`, `Watney`, or an agent name), `Time` (from the event), `Text`, `FromWatney` (bool; true when a Watney narration replaced the template). `Ticker` keeps nothing; it is a function of the event list, last 50 lines, oldest first.

Templates (`kind` to text): started, progress, done, question, bug_found, decision, spec_status, and refusal (a `decision` row whose `detail.refused` is true; the ticker shows the Watney-declining line); each has a test.

## ColonyView (reader output)

Tolerant projection of colony JSON; see `contracts/colony-input.md`: `Features[]`, `Agents[]`, `Kinds[]`, `Warnings[]`, `Stale` sections, `EmptyColony` flag.
