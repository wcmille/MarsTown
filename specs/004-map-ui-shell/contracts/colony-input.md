# Contract: colony JSON read by the scene

Written from the 003 spec (003 is not yet planned; see research R4 and proposal P3). The scene reads these fields and ignores the rest. A missing field means "not present", never an error (FR-008).

```json
{
  "model_version": 1,
  "kinds": ["building", "house", "data_core", "agent", "progress_bar", "stale_mark", "cutaway"],
  "features": [
    { "number": "004", "name": "map-ui-shell", "status": "Draft",
      "tasks_done": 4, "tasks_remaining": 6, "no_tasks": false,
      "progress": 0.4, "stale": false }
  ],
  "agents": [
    { "name": "Hodor", "house": true, "readable": true,
      "place": { "type": "feature_construction_site", "feature": "004" },
      "stale": false }
  ],
  "warnings": [ { "message": "..." } ],
  "stale_sections": ["agents"]
}
```

Rules:
- `progress` is 0 to 1 and is drawn as given. The scene never divides done by total.
- `tasks_done` and `tasks_remaining` are true counts; the scene caps the height at 30 floors itself.
- An agent has a house if `house` is true; Watney never appears with a house (the model omits it; the scene also ignores a house for an agent named Watney).
- `place.type` equal to `feature_construction_site` with a `feature` number puts that agent inside that building (cutaway). Any other place leaves the agent at its house in this feature.
- `readable: false` draws the unreadable house (research R8).
- `stale: true` on a feature or agent, or its section named in `stale_sections`, draws the stale mark.
- Empty colony: no features and no agents. The data core is drawn and the ticker says the colony is empty.

## Event JSON read by the ticker

Rows as returned by `marstown query --history` (002 contracts/marstown-cli.md): `id`, `agent`, `kind`, `feature`, `place_type`, `recorded_at`, `actor`, and `text` for kind `narration`. Refusals (from 003) arrive as rows with `kind: "refusal"`, `action`, `actor`, `reason`.
