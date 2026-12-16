# Contract: snapshot input (what time-lapse needs from feature 8)

Feature 8's plan owns the snapshot folder and file format ([008 data-model.md](../../008-farm-and-sols/data-model.md): `snapshots/sol-NNNN.json`, the envelope `{snapshot_version, sol, date, model_version, colony, farm, tests, gone_files}`, the main checkout's copy found through 008's `MainCheckout` and `SnapshotStore`). Reconciled 2026-12-16. This feature consumes them through `ISnapshotSource` and needs only the following. If feature 8 differs, only `FileSnapshotSource` changes.

## Files

- One JSON file per sol, in one folder, found through feature 8's locator (the main checkout's copy, proposal P5).
- The sol number is in the file name (for example `sol-0004.json`). Files whose names carry no sol number are ignored.
- Files are plain JSON text, read only.

## Envelope

```json
{ "snapshot_version": 1, "sol": 4, "date": "2026-12-20", "model_version": 1, "colony": { }, "farm": { }, "tests": { }, "gone_files": [ ] }
```

| Field | Rule |
|---|---|
| `snapshot_version` | integer; above 1 means `NewerVersion` |
| `sol` | integer; must equal the number in the file name, else `Unreadable` |
| `date` | `yyyy-MM-dd`; anything else is `Unreadable` |
| `model_version` | integer, feature 8's envelope also carries feature 3's `model_version`; above the version the renderer supports means `NewerVersion` too |
| `colony` | the derived colony as feature 3's JSON; given to the scene renderer unchanged |
| `farm`, `tests`, `gone_files` | feature 8's other envelope members; ignored here |

Unknown extra fields are ignored.

## Interface

```csharp
public interface ISnapshotSource
{
    IReadOnlyList<int> ListSols();          // sol numbers that have a file, ascending
    SnapshotRead Read(int sol);              // bytes or an error; never writes
}
```

## Guarantees this feature makes

- It never creates, edits, renames or deletes a file in the folder.
- It never reads any file other than the snapshot files.
