# Contract: colony JSON read by the scene

Reconciled (2026-12-16) with feature 003's published contract, [003 colony-json.md](../../003-colony-model/contracts/colony-json.md), which is the authority. The first draft of this file was written before 003 was planned and used other names (`kinds`, `no_tasks`, `readable`, `stale`, `stale_sections`, `place.type` = `feature_construction_site`, a string `number`); those are gone. The scene reads the fields below and ignores the rest. A missing field means "not present", never an error (FR-008). A `model_version` newer than the scene knows is refused with a banner, as 003 requires.

```json
{
  "model_version": 1,
  "features": [
    { "id": "004-map-ui-shell", "number": 4, "name": "Map, UI Shell and Watney's Data Core",
      "status": "Draft", "status_synced": true, "stage": "annotated-hologram",
      "tasks_done": 4, "tasks_remaining": 6, "placeholder_height": false, "progress": 0.4, "tasks_tentative_done": 6 }
  ],
  "agents": [
    { "name": "Hodor", "known": true, "house": "house:hodor", "workplace_types": ["construction-site"],
      "place": "construction-site:004-map-ui-shell",
      "last_report": { "kind": "progress", "live": true } }
  ],
  "places": [ { "id": "colony-center", "type": "colony-center" } ],
  "objects": [ { "id": "building:004-map-ui-shell", "kind": "building", "place": "construction-site:004-map-ui-shell", "label": "004" } ],
  "messages": [ { "from": "Watney", "text": "...", "recorded_at": "..." } ],
  "warnings": [ { "code": "store-missing", "subject": "store", "message": "..." } ]
}
```

Rules:
- `progress` is 0 to 1 and is drawn as given. The scene never divides done by total.
- `tasks_done` and `tasks_remaining` are true counts (the label total is their sum); the scene caps the height at 30 floors itself. `placeholder_height` true means no task lines: height is the one-floor placeholder and the label has no task count. The label number is `number` as three digits (`004`); a null number uses the id.
- `tasks_tentative_done` (003 T055) is the done count an agent reported before the merge, or null. When it is above `tasks_done` the extra floors are tentative (T043): walls with a dashed outline and no fill, dashed floor lines, drawn between the solid and the outline floors and scaled like the solid part above 30 floors; the label reads `004 name · 4/10 tasks (6)` (merged done / total, the reported count in brackets). Merged tasks stay solid, and the progress bar still draws `progress`. Null, or a value not above `tasks_done`, draws the building as before.
- `stage` is one of `blueprint`, `hologram`, `annotated-hologram`, `solid` (hyphenated, as 003 writes it).
- An agent has a house when `house` is not null. Watney, `Commander`, `StatusSync` and `MarsTown` are reserved names that 003 leaves out of `agents`; the scene also ignores them if they appear.
- `place` is a place id string. `construction-site:<feature id>` puts the agent inside the building whose `features[].id` equals the part after the colon (cutaway). Any other place leaves the agent at its house in this feature (places other than construction sites are drawn by later features).
- Place and object kind names are 003's registry names, hyphenated (`construction-site`, `colony-center`, `data-core`, `trash-item`, ...). The scene builds its drawn-kind list from `objects[].kind` and checks it against 003's registry (`ObjectKinds`), not against a list sent in the JSON.
- Stale and unreadable marks come from 003's own signals, not from fields the scene invents:
  - a feature is stale when its `status_synced` is `false` or a `spec-file-missing` or `status-out-of-step` warning has its id as `subject`;
  - the agents section and the message list are stale when a `store-missing` or `store-unreadable` warning is present;
  - an `agent-name-missing` warning (its `subject` is the definition file) draws that agent's own house, `house:<file name lower-cased>`, as the dashed "?" house labeled "unreadable".
- Empty colony: no features and no agents. The data core is drawn and the ticker says the colony is empty.
- Extra sections added by later features through 003's contributor hook (`desk`, `trash`, ...) are ignored here, except `agents[].presence` and `presence_at`, which 005 adds and the scene draws (see 005 contracts/presence-library.md).

## Re-checked against 003's output (T039, 2026-12-16)

`ColonyContractTests` reads JSON written by 003's `ColonyOpener` and `ColonyJson` (003 T001-T018). Features, agents, houses, object kinds and warnings read as above. Two differences were settled by the developer (2026-12-16):

- Outside a git repository 003 writes `not-a-git-repository` and no `store-missing`. The houses are not marked stale there; the warning already says it.
- For a definition file without `name:`, 003 writes `agent-name-missing` (subject: the file) and still adds the agent, named from the file name, with its house (`broken.md` gives `house:broken`). The scene draws that one house as unreadable (dashed, "?", labeled "unreadable") and no second house. A warning whose file matches no house draws nothing.

## Event JSON read by the ticker

Rows as returned by `marstown query --history` (002 contracts/marstown-cli.md and [002 template-v2.md](../../002-colony-store/contracts/template-v2.md)): `id`, `agent`, `actor`, `kind`, `feature`, `place_type`, `recorded_at`, `message` and `detail`. A narration's text is its `message`. A refusal is a `decision` row with `detail.refused` true (`detail.action`, `detail.actor`, `detail.reason`), written by 003 for Watney's declined actions; there is no `refusal` kind. A narration with `detail.replaces_event_id` replaces the template line of that event.

Checked against 002's real store (T040, 2026-12-16): a history row names its id `event_id` (the ticker also accepts `id`), and `actor` is `commander`, `watney` or `agent`; the source of an agent's line is its `agent` field. The game reads the rows with 003's store (`ColonyStore.History`) and the colony with `ColonyOpener` over `StoreReader`; it only reads.
