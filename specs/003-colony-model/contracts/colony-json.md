# Contract: colony JSON

Single document, compact, UTF-8, LF, properties in the order shown, lists ordered as in research R12. Paths relative, never absolute.

```json
{
  "model_version": 1,
  "features": [
    {"id":"002-colony-store","number":2,"name":"Colony Store","status":"Planned","status_text":"Planned (2026-12-16)",
     "status_synced":true,"stage":"solid","tasks_done":3,"tasks_remaining":33,"placeholder_height":false,"progress":0.0833,"tasks_tentative_done":null}
  ],
  "agents": [
    {"name":"Hodor","known":true,"house":"house:hodor","workplace_types":["construction-site"],
     "place":"construction-site:002-colony-store",
     "last_report":{"kind":"progress","feature":"002-colony-store","place_type":null,"recorded_at":"2026-12-16T10:00:00.000Z","live":true}}
  ],
  "places": [{"id":"colony-center","type":"colony-center"}],
  "objects": [{"id":"building:002-colony-store","kind":"building","place":"construction-site:002-colony-store","label":"002"}],
  "trash": [{"kind":"worktree","name":"old-work","reason":"path-missing"}],
  "messages": [{"from":"Watney","text":"...","recorded_at":"2026-12-16T10:05:00.000Z"}],
  "review_flags": [{"feature":"003-colony-model","from":"Draft","to":"Planned","changed_by":"someone"}],
  "warnings": [{"code":"store-missing","subject":"store","message":"..."}]
}
```

`progress` is rounded to four decimals. `last_report` is null when there is none. A feature, agent or place with no value for an optional field emits `null`, never omits it. A newer `model_version` than a reader knows must be refused by that reader.

## Contributor slots (template v2 asks)

Contributors may add: a top-level property (for example `desk`), extra properties on items of `agents[]` (for example `presence`), `places[]` (`locked`, `findings`) and `trash[]`, and extra `objects[]` of registered kinds. Contributor output follows the core properties, in registration order, so a colony with no contributors is unchanged. `places[].locked` is emitted by the model for the facility (true when destroyed). Reserved agent names never appear in `agents[]`.
