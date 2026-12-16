# Contract: workplace data in the colony JSON

Colony JSON is stable and ordered (feature 3 FR-018). Key names follow [003 colony-json.md](../../003-colony-model/contracts/colony-json.md); `places[].findings` is added through 003's contributor hook ([002 template-v2.md](../../002-colony-store/contracts/template-v2.md) section 9) and the beacons are entries of 006's `desk.beacons[]`.

## Places

```json
{ "id": "audit-office", "type": "audit-office", "label": "AUDIT OFFICE", "shape": "rectangle",
  "findings": [ { "id": "F-12", "title": "...", "needs_decision": true } ] }
```

`review-office` and `architecture-place` have no `findings` key. `findings` lists open findings only, ordered by event id.

## Beacons (feature 6's structure)

```json
{ "kind": "xavier-suggestion", "label": "Xavier: 2", "count": 2,
  "items": [ { "id": "S-1", "title": "...", "raised_by": "Xavier", "at": "..." } ] }
{ "kind": "scrooge-finding", "label": "Scrooge: <title>", "count": 1,
  "items": [ { "id": "F-12", "title": "...", "raised_by": "Scrooge", "at": "..." } ] }
```

No beacon of a kind appears when it has no open items. Only findings with `needs_decision: true` count for `scrooge-finding`.

## Warnings (003's codes and shape `{code, subject, message}`)

```json
{ "code": "place-type-not-listed", "subject": "Wright", "message": "Wright reported place type 'x' but lists: farm, architecture-place" }
{ "code": "workplace-unknown-type", "subject": "<agent>", "message": "..." }
```

The codes are 003's (a report naming a type the agent does not list; a `Workplace:` type not in the registry). Reconciled 2026-12-16; this feature defines no warning shape of its own. The place type names are 003's hyphenated registry names; the registry gains `audit-office` and `review-office` (002 template-v2.md section 9 item 6), and Wright's `architecture-place` is the existing registry entry whose label this feature sets to ARCHITECTURE OFFICE.


The agent stays at its house. No error is raised.
