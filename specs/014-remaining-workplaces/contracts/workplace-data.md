# Contract: workplace data in the colony JSON

Colony JSON is stable and ordered (feature 3 FR-018). This feature adds the following; key names follow feature 3's colony schema and are reconciled in T001.

## Places

```json
{ "type": "audit_office", "label": "AUDIT OFFICE", "shape": "rectangle",
  "findings": [ { "id": "F-12", "title": "...", "needs_decision": true } ] }
```

`review_office` and `architecture_office` have no `findings` key. `findings` lists open findings only, ordered by event id.

## Beacons (feature 6's structure)

```json
{ "kind": "xavier_suggestion", "label": "Xavier: 2", "count": 2,
  "items": [ { "id": "S-1", "title": "...", "raised_by": "Xavier", "at": "..." } ] }
{ "kind": "scrooge_finding", "label": "Scrooge: <title>", "count": 1,
  "items": [ { "id": "F-12", "title": "...", "raised_by": "Scrooge", "at": "..." } ] }
```

No beacon of a kind appears when it has no open items. Only findings with `needs_decision: true` count for `scrooge_finding`.

## Warnings (produced by feature 5's presence code)

```json
{ "code": "workplace_not_listed", "agent": "Wright", "place_type": "...", "listed": ["farm", "architecture_office"] }
{ "code": "unknown_workplace_type", "agent": "...", "place_type": "..." }
```

The agent stays at its house. No error is raised.
