# Contract: `bug_found` priority (018)

An addition to `specs/002-colony-store/contracts/template-v2.md` and `docs/colony-report-template.md`.

## Report

```json
{"template_version":2,"actor":"agent","agent":"Floyd","kind":"bug_found","message":"hunt",
 "detail":{"count":2,"bugs":[
   {"id":"B1","description":"Crash on empty panel","test":"Panel_empty_does_not_crash","priority":1},
   {"id":"B2","description":"Typo in help text"}]}}
```

## Field

| Field | Type | Required | Rule |
|---|---|---|---|
| `detail.bugs[].priority` | integer | no | 1 (high), 2 (medium) or 3 (low). Missing means unknown. Any other value (0, 4, 1.5, text, boolean, null) is rejected, naming the field, and the report changes nothing |

- Template version 2 only is checked. A version 1 `bug_found` keeps a free `detail`; its `priority` is read the same way and a bad value reads as unknown.
- No new template version; old reports stay valid and read as unknown.
- A later `bug_found` that names the test of an alien already fighting, and gives a priority, replaces that alien's priority.

## Colony JSON (read by the scene)

- `aliens` (the alien colony JSON): each alien has `priority`.
- `aliens.sites[].shapes[].priority`: one of `high`, `medium`, `low`, `unknown`; missing or other reads as `unknown`.
