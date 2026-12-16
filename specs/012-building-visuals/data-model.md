# Data Model: Building Visuals

## BuildingInput (from the colony, read-only)

| Field | Type | Source |
|---|---|---|
| `Number` | int | feature number |
| `Name` | string | feature name |
| `Status` | Draft or Planned | spec status line, as the model gives it |
| `Stage` | Blueprint, Hologram, AnnotatedHologram, Solid | model stage |
| `TasksTotal` | int | true count; 0 = no tasks |
| `TasksDone` | int | done count, 0 to TasksTotal |
| `Progress` | double 0..1 | model's progress number, shown by the bar, never computed here |
| `AgentInside` | string or none | name of an agent whose place is this building |

Rules checked on input: TasksDone is not more than TasksTotal (clamped, with a warning in the view); a Planned or Draft status is never rejected.

## BuildingView (derived, record)

| Field | Rule |
|---|---|
| `Stage` | as input |
| `FloorsDrawn` | min(TasksTotal, 30); 0 when no tasks |
| `HeightFloors` | FloorsDrawn, or 1 (placeholder) for hologram with no tasks, or 0 for blueprint |
| `SolidFloors` | TasksTotal <= 30: TasksDone. TasksTotal > 30: floor(30 x TasksDone / TasksTotal), at least 1 when TasksDone > 0, at most 29 until TasksDone = TasksTotal (so 40 tasks, 12 done: 9) |
| `WireFloors` | FloorsDrawn - SolidFloors |
| `FloorLines` | FloorsDrawn |
| `Stakes` | Status is Planned and not finished |
| `RoofFlag` | TasksTotal > 0 and TasksDone = TasksTotal |
| `RoofState` | Cutaway iff AgentInside and Stage is AnnotatedHologram or Solid; else Closed; Blueprint and Hologram: None |
| `AgentVisible` | AgentInside present |
| `Label` | `NNN name`, plus ` - N tasks` when TasksTotal > 0 |
| `ProgressFraction` | input Progress, copied |

Finished = TasksTotal > 0 and TasksDone = TasksTotal.

## DisplayList

Ordered list of primitives: `Polygon`, `Line`, `Text`, `SpriteOp` (see research R3, R9). Painting is deterministic: the same view and sprite set give the same list.

## Sprites

`SpriteKey` (9 keys, research R9), `SpriteRef(path)`, `ISpriteSet.TryGet(SpriteKey)`.

## State transitions

A feature moves Blueprint -> Hologram -> AnnotatedHologram -> Solid as the model's stage changes; each change gives a new view and list. Stakes appear when Status becomes Planned and vanish when the last task is done, when the flag appears.
