# Contract: what feature 012 adds to `MarsTown.Scene`

An in-process library contract (no CLI or network, except the `--sprites` option). The existing contracts stay as they are: the colony JSON is [004 colony-input.md](../../004-map-ui-shell/contracts/colony-input.md) (reconciled with 003), the primitives are `Primitives.cs`.

## Input

No new input fields. The scene reads `FeatureView.Stage`, `Status`, `TasksDone`, `TasksRemaining`, `TasksTentativeDone`, `PlaceholderHeight` and `Progress`, and the agent's place or presence for the cutaway.

## New or changed part names (primitives of a building, `ObjectId` `building:<id>`)

| Part | Primitive | When |
|---|---|---|
| `blueprint` | polygon, `Fill.Outline`, dashed, lift 0 | stage `blueprint` with no tasks (replaces `floor_placeholder` and the roof) |
| `blueprint_grid` | lines | blueprint of a Planned spec |
| `floor_hologram` | wall polygons, `Fill.Outline`, not dashed, one floor | no tasks and stage not `blueprint` (replaces `floor_placeholder`) |
| ~~`task_tag` (`task_tag_box`, text `T1`, `T2`)~~ | removed 2026-12-16 | never drawn; a test asserts no `task_tag` or `task_tag_box` part and no `T1` or `T2` text on any building |
| `stake`, `stake_flag` | line and polygon, four of each at the footprint corners | status makes it cleared and not finished |
| `roof_flag` (`roof_flag_pole`) | line and polygon on the roof | finished |
| `window` | small solid polygons on both walls | finished |
| `sprite` | `SpritePrimitive(key, bounds, path)` | US5, only where a sprite exists |

Existing parts (`floor_solid`, `floor_tentative`, `floor_outline`, `floor_line`, `roof`, `cutaway`, `label`, `progress_*`, `stale_*`) keep their names. `cutaway` is now drawn only on a building that has a roof: tasks exist (annotated hologram or solid); never on a blueprint or hologram.

## Lot and inset (US6, 2026-12-16)

| Part | Primitive | Drawn when |
|---|---|---|
| `lot` | polygon (kind `building`), the full 2 by 2 diamond at ground level, plain edge, first primitive of the object | every feature building |

Rule: every body part (`floor_*`, `floor_line`, `roof`, `cutaway`, `blueprint`, `blueprint_grid`, `floor_hologram`, `roof_flag*`, `window`, sprites) stands on the body diamond, the lot moved in by `Layout.BuildingInset` (1/4 tile, 1.5 by 1.5 tiles); `stake` and `stake_flag` stand on the lot corners. Heights, part names (other than the new `lot`) and the object's tile and size are unchanged. `ISpriteSet` has no key for the lot.

## Cutaway: back walls (2026-12-16, FR-021, FR-022)

| Part | Primitive | Drawn when |
|---|---|---|
| `back_wall` | polygons on the two back ground edges (three far faces for the hexagon office), ground to the building's height; fill and dash by floor kind; one name for every roofed type (the colony center already uses it) | a body with a roof and an agent inside |
| `back_baseboard` | polygon per back face, 4 px tall along the floor, fill `Palette.InteriorBaseboard` #5A4632; the back faces' own fill is `Palette.InteriorPanelLeft` #D8C4A0 or `InteriorPanelRight` #C4B08C (edge `InteriorEdge` #6B5A40; outline floors: no fill, edge `InteriorTrim`), replacing the 70 percent shade of the outer colors (SUPERSEDED 2026-12-16, FR-023) | with every `back_wall`, including the colony center's |
| `back_trim` | polygon per back face, 2 px tall along the top edge, fill `Palette.InteriorTrim` #F3EAD6 | with every `back_wall` |
| `cutaway_floor` | polygon, the body diamond at ground level | feature building with the cutaway |
| `office_floor` | polygon, the office footprint at ground level | occupied office |
| `house_floor` | now at ground level (was at the eaves) | house with a sleeper |
| `cutaway` | unchanged: the roof diamond, dashed amber, outline, after the back walls | as before |

While the roof is open the parts `floor_solid`, `floor_tentative`, `floor_outline`, `roof` (building), `wall`, `door`, `roof` (house) and `office_wall`, `office_roof` (office) are NOT drawn; `floor_line`, `window` and `roof_flag_pole` stand on the back walls and the back top corner. The `lot`, `label`, `progress_*`, `stale_*` and the stakes are unchanged. No new `SpriteKey`.

## Rules (pure, deterministic)

- `Floors(done, remaining)`: unchanged up to 30 tasks; above 30, `solid = max(1, 30 x done / total)` when `done > 0`, never above 29 until `remaining == 0`.
- Finished: `done > 0 && remaining == 0 && !placeholder`; then stakes are never drawn and the flag and windows are.
- Cleared: `Status` equals `Planned` (or `In progress`, if accepted), ignoring case.
- Same `ColonyView`, ticker, farm and sprite set give an equal `Scene` (records, `EquatableArray`).

## Sprites (US5)

```text
enum SpriteKey { Blueprint, Hologram, SolidFloor, OutlineFloor, Roof, Cutaway, RoofFlag, Window, Stakes }
interface ISpriteSet { SpriteRef? TryGet(SpriteKey key); }          // SpriteRef(path)
SceneBuilder.Build(view, ticker, farm, ISpriteSet sprites)          // the existing overloads call it with EmptySpriteSet
```

- With `EmptySpriteSet` the scene equals today's scene, primitive for primitive.
- A key with a sprite replaces that part's polygons and lines with `SpritePrimitive`s (a floor sprite repeats once per solid floor); every other part stays a shape.
- `FolderSpriteSet` maps `<key>.png` (lower case) in a folder to a `SpriteRef` when the file exists and starts with the PNG signature (it does not decode). A missing folder is an empty set. It never throws.
- `PrimitiveRenderer` (Game) decodes the PNG and draws it at the bounds; if a file that passed the signature check cannot be decoded, it skips that sprite without an error and the scene stays valid. The colony view is never touched.
