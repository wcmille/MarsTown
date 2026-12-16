# Contract: snapshot file, version 1

Path: `snapshots/sol-NNNN.json` (four digits) at the repository root. Left uncommitted by the game; Picard commits it.

```json
{
  "snapshot_version": 1,
  "sol": 4,
  "date": "2026-12-16",
  "model_version": 1,
  "colony": { },
  "farm": {
    "state": "fresh",
    "report": { "run_date": "2026-12-16 09:10", "commit": "abc1234" },
    "plots": [ { "path": "src/A.cs", "label": "A.cs", "weight": 40, "state": "healthy", "rect": [0, 0, 300, 200] } ]
  },
  "tests": { "status": "ran", "results": [ { "name": "T1", "outcome": "red" } ] },
  "gone_files": [ "src/Old.cs" ]
}
```

- `colony` is feature 3's colony JSON as derived at that moment; this feature does not interpret it.
- `tests.status` is `ran` or `unreadable` (then `results` is empty).
- Keys are written in this order and lists are sorted (plots by weight descending then path), so the same inputs give identical bytes.
- A reader that meets a larger `snapshot_version` treats the file as unavailable (feature 13).
