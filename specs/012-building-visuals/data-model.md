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
| `Cutaway` | `HasRoof` and an agent is inside (by place or presence row, as built in 004 and 005) |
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
| Not inset | houses, colony center, offices, data core, farm, alien sites |

New part: `lot`. No new input field; `FeatureView` is unchanged.

## State transitions

A feature moves blueprint, hologram, annotated hologram, solid, finished as its files and tasks change; each change gives a different primitive list. Stakes appear when the status clears the spec and vanish when the last task is done, when the flag and windows appear. Nothing is stored between builds.
