# Data Model: Time-lapse

Nothing here is stored. All of it is derived in memory from the snapshot files; the session holds no colony data beyond the entry on screen (spec Key Entities).

## SolEntry (one sol on the timeline)

| Field | Type | Notes |
|---|---|---|
| `Sol` | integer | the sol number, from the file name (or the gap) |
| `Availability` | `Available`, `Missing`, `Unreadable`, `NewerVersion` | see rules below |
| `Date` | date, null | from the envelope, only when `Available` |
| `Colony` | JSON object, null | the colony as stored; only when `Available` |
| `Reason` | text | fixed text per availability (not copied from the file) |

Rules:
- `Missing`: a number between the lowest and highest sol found that has no file.
- `Unreadable`: the file cannot be read or parsed, has no envelope fields, has a `date` that is not a date, or its `sol` differs from its file name.
- `NewerVersion`: the envelope parses and `snapshot_version` is greater than the supported version (1), or its `model_version` is greater than the colony model version the renderer supports.
- `Available`: everything else.

## Timeline

- `FirstSol`, `LastSol` (null for no snapshots), `Count` (number of sols in range, gaps included), `Entry(sol)` (reads the file on demand through `ISnapshotSource`).
- Zero files: `LastSol` is null, `Count` is 0. One file: `FirstSol == LastSol`.

## TimeLapseSession (the replay state)

| Field | Type | Notes |
|---|---|---|
| `Mode` | `Closed`, `Empty`, `Paused`, `Playing`, `AtEnd` | `Empty` when there are no snapshots |
| `CurrentSol` | integer, null | null when `Empty` or `Closed` |
| `SpeedIndex` | integer | index into `PlaybackSpeeds` (default 0 = 1 sol per second) |
| `Accumulated` | TimeSpan | time since the last advance; kept across a speed change |

Transitions:
- `Open` -> `Empty` (no snapshots) or `Paused` at `FirstSol`.
- `Play`: `Paused` -> `Playing` (if `CurrentSol` is the last sol, -> `AtEnd`). `Playing` and `AtEnd`: no change.
- `Pause`: `Playing` -> `Paused`.
- `Tick(elapsed)` while `Playing`: add elapsed; for each full `1/speed` seconds move to the next sol; on reaching `LastSol` -> `AtEnd`.
- `StepBack` / `StepForward`: move one sol if one exists in that direction, else nothing and no error. A step from `AtEnd` back -> `Paused`. A step forward onto the last sol from `Paused` stays `Paused`.
- `JumpTo(sol)`: if `FirstSol <= sol <= LastSol`, set `CurrentSol` and `Paused`; otherwise no change and a message "no such sol" (not an error dialog).
- `SetSpeed(index)`: allowed in any mode; does not reset `Accumulated`.
- `Exit` -> `Closed` from any mode.

## View (what the UI and ticker read)

`TimeLapseView`: `Mode`, `Sol`, `LastSol`, `Entry` (a `SolEntry`), `Note` (for example "only one sol is stored"), `Speed`, `Narration` (one ticker line).

## Gate result

`GateResult`: `Allowed`, or `ReadOnlyRefusal` with the action name and the fixed message. Never an event, never a permission-table refusal.

## Snapshot envelope consumed (feature 8 writes it)

See [contracts/snapshot-input.md](contracts/snapshot-input.md).
