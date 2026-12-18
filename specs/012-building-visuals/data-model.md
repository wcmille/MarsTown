# Data Model: Building Visuals

No new input type and no new view class. The scene reads 004's `FeatureView` and writes 004's `Primitive` records. Only the derived facts, parts and one new primitive are listed.

## FeatureView fields used (read-only, from 004 `ColonyView.cs`)

| Field | Used for |
|---|---|
| `Stage` | `blueprint` or not, for a feature without tasks only |
| `Status` | stakes (compared case-insensitively, never validated) |
| `TasksDone`, `TasksRemaining` | floors (unchanged), finished |
| `TasksTentativeDone` | tentative floors (004 T043); never counts as done for finished |
| `PlaceholderHeight` | no tasks: blueprint or hologram drawing |
| `Progress` | the bar, as given |

## Derived facts (private to `SceneBuilder`, computed per feature)

| Fact | Rule |
|---|---|
| `Finished` | `TasksDone > 0 && TasksRemaining == 0 && !PlaceholderHeight` |
| `Cleared` | `Status` is `Planned` (or `In progress`, if accepted) |
| `Stakes` | `Cleared && !Finished` |
| `Flat` | `PlaceholderHeight && Stage == "blueprint"` |
| `HasRoof` | tasks exist (`!PlaceholderHeight`); the hologram box has an outline top but no roof to cut |
| `Cutaway` | `HasRoof` and an agent is inside (by place or presence row, as built in 004 and 005); drawn as back walls, interior floor and the dashed line, with no front wall and no roof (amended 2026-12-16, FR-021) |
| `Flag`, `Windows` | `Finished` |
| ~~`Tags`~~ | removed 2026-12-16 (was `!PlaceholderHeight && TasksDone == 0 && TasksRemaining > 0`); a tasks-none-done feature draws one outline floor per task, a plan-only feature the one-floor hologram box |
| Solid floors above 30 tasks | `max(1, floor(30 x done / total))` when `done > 0`, `30` when all done, never above 29 otherwise |

Stakes and flag are exclusive by construction (`Stakes` needs `!Finished`, `Flag` needs `Finished`).

## Primitive parts added (see [contracts/scene-extension.md](contracts/scene-extension.md))

`blueprint`, `blueprint_grid`, `floor_hologram`, `stake`, `stake_flag`, `roof_flag_pole`, `roof_flag`, `window`, `sprite`.

## SpritePrimitive (US5)

`SpritePrimitive(ObjectId, Kind, Part, SpriteKey Key, Point2 TopLeft, int Width, int Height, string Path)`: a `Primitive` like the others. `SpriteKey` has nine values (research R8). `ISpriteSet.TryGet(SpriteKey)` returns `SpriteRef(Path)` or null. `EmptySpriteSet` always returns null.

## Lot and body (US6, 2026-12-16)

| Fact | Rule |
|---|---|
| `Lot` | the building's tile area: `Diamond(tile, BuildingSize = 2, 0)`, part `lot`, first primitive of the object, plain edge |
| `Body` | the same diamond with each side moved in by `Layout.BuildingInset` = 1/4 tile (a 1.5 by 1.5 tile foot; 16 px by 8 px at the sides, 8 px down at the top); all floors, roof, blueprint, hologram, windows, flag and sprite bounds stand on it |
| Heights | unchanged: `Layout.FloorHeight` = 4 px per floor, cap 30, placeholder and hologram heights |
| Stakes | at the lot corners; the blueprint grid on the inset blueprint |
| Hit area | lot plus body (same object id); agent spot = lot center (`MapPlaces.BuildingSpot`) |

Amended 2026-12-18: the agent spot above is that of a lone agent (005 FR-025 to FR-027). A roofed, unoccupied building also has the parts `roof_panel` and `roof_number` (FR-024).
| Not inset | houses, colony center, offices, data core, farm, alien sites |

New part: `lot`. No new input field; `FeatureView` is unchanged.

## State transitions

A feature moves blueprint, hologram, annotated hologram, solid, finished as its files and tasks change; each change gives a different primitive list. Stakes appear when the status clears the spec and vanish when the last task is done, when the flag and windows appear. Nothing is stored between builds.

## Cutaway body (2026-12-16, FR-021, FR-022)

| Fact | Rule |
|---|---|
| Front walls | the body diamond's edges `[3]-[2]` and `[2]-[1]` (left-front and right-front); never drawn while the roof is open |
| Back walls | the edges `[3]-[0]` and `[0]-[1]`, ground to the building's height, 70 percent shade of the outer wall colors (SUPERSEDED 2026-12-16 by FR-023: `Palette.InteriorPanelLeft` #D8C4A0 and `InteriorPanelRight` #C4B08C, edge `InteriorEdge` #6B5A40, plus a 4 px baseboard `InteriorBaseboard` #5A4632 and a 2 px trim `InteriorTrim` #F3EAD6 along each back face); per floor kind (solid, tentative dashed, outline) |
| Interior floor | `cutaway_floor`: the body diamond at ground level |
| Cut edge | `cutaway`: the body diamond at the building's height, dashed amber outline, drawn after the back walls |
| Windows, flag | on the back walls and the back top corner while open |
| Houses, offices | the same rule (a house: floor at ground level, no door; hexagon office: far faces `k = 3..5`); the colony center already conforms |
| Unchanged | height, lot, label, bar, stale mark, stakes, agent spot, figure draw order (after the building) |

New parts: `back_wall`, `cutaway_floor`, `office_floor`, `back_baseboard`, `back_trim` (interior look, 2026-12-16). No new input field.
