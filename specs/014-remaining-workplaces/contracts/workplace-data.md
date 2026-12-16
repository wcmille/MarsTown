# Contract: workplace data in the colony JSON

Colony JSON is stable and ordered (feature 003 FR-018). Key names follow [003 colony-json.md](../../003-colony-model/contracts/colony-json.md); `places[].findings` is added through 003's contributor hook (`ColonyExtensions.SetPlaceField`, [002 template-v2.md](../../002-colony-store/contracts/template-v2.md) section 9) by `WorkplaceContributor` in `MarsTown.Workplaces`, and the beacons are entries of 006's `desk.beacons[]`, produced by two `IBeaconKind`s.

## Places

```json
{ "id": "audit-office", "type": "audit-office",
  "findings": [ { "id": "F-12", "title": "...", "needs_decision": true } ] }
```

`review-office`, `farm` and the other places have no `findings` key. `findings` lists open findings only, ordered by event id; the key is absent when the store is missing or no finding is open. The label and shape of a place are the scene's, not in the JSON.

## Beacons (feature 006's structure, `desk.beacons[]`)

```json
{ "kind": "xavier-suggestion", "label": "Xavier: 2", "count": 2,
  "items": [ { "ref": "S-1", "subject": "...", "raised_by": "Xavier", "raised_at": "...", "text": "..." } ] }
{ "kind": "scrooge-finding", "label": "Scrooge: <title>", "count": 1,
  "items": [ { "ref": "F-12", "subject": "...", "raised_by": "Scrooge", "raised_at": "...", "text": "..." } ] }
```

The item fields are 006's `BeaconItem` (`Ref`, `Subject`, `RaisedBy`, `RaisedAt`, `Deferred`, `Text`); T001 confirms the JSON spelling. No beacon of a kind appears when it has no open items. Only findings with `needs_decision: true` count for `scrooge-finding`. Titles are cut for the list only; `text` keeps the full title.

## Presence of several Wrights (feature 005's rows, unchanged)

One `agents[].presence` row per Wright worktree, each with `worktree_path`, `branch`, `place` `farm` and a label `Wright (<branch>)` when there is more than one. The scene derives each Wright's square from these rows (apron slot by ordinal order of `worktree_path`, research R13); no key is added.

## Warnings (003's codes and shape `{code, subject, message}`)

```json
{ "code": "place-type-not-listed", "subject": "Wright", "message": "report names place type 'x', which is not in the agent's Workplace: list; the agent stays at its house" }
{ "code": "workplace-unknown-type", "subject": "<agent>", "message": "..." }
```

The codes are 003's, with hyphens (the old draft of this contract spelled other names; they do not exist). This feature defines no warning of its own. The agent stays at its house and no error is raised.