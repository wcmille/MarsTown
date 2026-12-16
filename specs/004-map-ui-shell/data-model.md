# Data Model: Map, UI Shell and Watney's Data Core

The scene keeps no state between builds (FR-001). All types are immutable records in `MarsTown.Scene`.

## Scene

- `Scene`: `Width`, `Height` (1280 x 720 for goldens), ordered `Primitive[]` (painter's order, back to front), `Banner` (text for empty or error-like states, else null).
- `Primitive` (base): `ObjectId` (stable: 003's object ids, for example `building:004-map-ui-shell`, `house:hodor`, `data-core`), `Kind` (a map-object kind name, hyphenated as 003 writes it; `ground` and `background` for the scenery), `Part` (which part of the drawing: `floor_solid`, `floor_outline`, `floor_line`, `floor_placeholder`, `roof`, `label_box`, `label`, `progress_bar`, `progress_fill`, `progress_text`, and so on). Painter's order replaces a layer number: scenery, then each object's body by iso depth, then every label on top.
  - `PolygonPrimitive`: points (screen pixels), `Fill` (solid, outline-only, hatch), `Color`, `OutlineColor`, `Dashed`.
  - `LinePrimitive`: two points, `Color`, `Dashed`, `Faint`.
  - `TextPrimitive`: text, position, integer scale, `Color`.

## Map object kinds drawn in this feature

The kind list is 003's registry (`ObjectKinds`: `building`, `house`, `agent`, `alien`, `trash-item`, `greenhouse`, `beacon`, `colony-center`, `data-core`), hyphenated. This feature draws `building` (its parts are floor_solid, floor_outline, floor_line, roof, the progress bar, a stale mark and a cutaway), `house`, `data-core`, `agent` and `colony-center`. The progress bar, stale mark and cutaway are parts of drawings, not map-object kinds. A kind in the list with no drawing yields a gray box with the kind name and a failing test (spec Edge Cases). Kinds other features draw (alien, trash item, greenhouse, beacon) form an allow-list in `SampleSheet.cs`; the completeness test (SC-004, task T032) fails by name for any kind in the model's list that is neither drawn here nor on the allow-list.

## Geometry constants (Layout)

- Tile: 64 x 32 px (2:1 isometric). Floor height: 4 px (developer decision with the mockup approval, docs/mockups/README.md; the first draft said 12 px). Placeholder height: 1 floor. Floor cap: 30 (FR-003). Building footprint: 2 x 2 tiles; house footprint 1 x 1.
- Grid placement (developer decision 2026-12-16, docs/style-guide/map.md "Growth directions"): Watney's data core stands in the first spot of the house row, and the houses follow it at x = 2, 4, 6, ... Tiles are in Watney coordinates (developer decision 2026-12-16): the data core is tile (0, 0); before that decision every ty was 6 less and the data core was (0, -6), with the same screen points. Buildings in colony order, 4 per row, starting at tile (3, 8), 3-tile pitch (`BuildingFirstY` 8 since 2026-12-16; it was 6; the offices and the colony center stand at ty 2 to 3, leaving four tiles of whitespace). Houses in a row at tile y = 0, pitch 2 (first draft: 3 tiles further down the ty axis, which put the houses behind the first buildings, so tall buildings hid them and their labels collided). Screen origin offsets are fixed constants so the same colony gives the same pixels.
- Floors (docs/mockups/README.md): up to 30 tasks, `solidFloors = done` and `outlineFloors = remaining`; above 30 tasks, `solidFloors = floor(30 x done / total)` (rounded down; rounding not yet confirmed by the developer) and `outlineFloors = 30 - solidFloors`; no tasks gives 0 solid, 0 outline, placeholder height 1. Tentative floors (T043): with `tasks_tentative_done` t above done, `tentativeFloors = t - done` up to 30 tasks, else `floor(30 x t / total) - solidFloors`, and the outline takes the rest. The true task count appears in the label ("004 name - 40 tasks"). The progress bar width is `progress * barWidth`, with the percent text `round(progress * 100)`; the scene never computes progress from counts (FR-004).

## TickerLine

`Source` (`commander`, `Watney`, or an agent name), `Time` (from the event), `Text`, `FromWatney` (bool; true when a Watney narration replaced the template). `Ticker` keeps nothing; it is a function of the event list, last 50 lines, oldest first.

Templates (`kind` to text): started, progress, done, question, bug_found, decision, spec_status, and refusal (a `decision` row whose `detail.refused` is true; the ticker shows the Watney-declining line); each has a test.

## ColonyView (reader output)

Tolerant projection of colony JSON; see `contracts/colony-input.md`: `Features[]`, `Agents[]`, `Kinds[]`, `Warnings[]`, `Stale` sections, `EmptyColony` flag.

## Amendment 2026-12-16 (camera, hover labels, colony center)

- `Scene` gains `Labels`: map from `ObjectId` to the label primitives (parts `label_box`, `label`); `Primitives` no longer holds them. `Scene.WithHover(string? objectId)` appends that object's labels last. `Scene.BoardBounds`: bounding box of the primitives of kind `ground`.
- `Camera(OffsetX, OffsetY, Scale)` keeps its shape; new operations `Drag`, `ZoomAt`, `Limit`. Constants: `MinVisible = 96` (px, D4), `PanStep`, `ZoomStep`, `MinScale`, `MaxScale` as built. The map area is 1280 by (720 minus the ticker strip).
- Hover target: `Hover.ObjectAt` returns an object id from body polygons (kinds `building`, `house`, `agent`, `data-core`, `colony-center`, `farm`, `workplace`, `alien`), topmost first; label parts are never targets.
- Geometry (Watney coordinates): colony center tile (0, 2), size 2 (decided 2026-12-16; it was proposed at (-2, 0)) (free: farm x -6 to -3, y 4 and down; house row x 2 and up at ty 0; audit office (4, 2) and review office (8, 2); data core (0, 0); tiles (2, 2) and (3, 2) between the center and the audit office stay empty). It is a kind in 003's registry and is always drawn. Its label text is "Colony center · Picard" when Picard is present, else "Colony center".
- `Scene` size is a parameter (default 1280 by 720); the map area is the scene above the ticker strip; `Camera.Resize(oldArea, newArea)` keeps the area's center focus (US11).
