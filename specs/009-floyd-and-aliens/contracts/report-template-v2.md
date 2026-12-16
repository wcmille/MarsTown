# Contract: report template version 2 (additions to feature 2)

Version 2 is accepted beside version 1. Everything in version 1 stays the same. In a v2 report, `template_version` is 2 and the rules below add to the common fields. Unknown top-level fields are still rejected. The same rules are checked by the C# validator and by SQL triggers (direct insert).

## `bug_found` (v2)

`detail` required:

```json
{ "count": 2,
  "bugs": [ { "id": "b1", "description": "crash on empty file", "test": "ReaderTests.EmptyFile" },
            { "id": "b2", "description": "off by one in the farm" } ] }
```

- `count`: whole number, 0 or more. Negative, fractional or non-number is rejected.
- `bugs`: array of exactly `count` entries (a report of 0 has `[]`).
- `bugs[].id`: 1-64 chars, non-blank, unique within the report.
- `bugs[].description`: string, at most 500 chars.
- `bugs[].test`: optional, 1-256 chars, non-blank; the name of the test once one exists.
- Reports of version 1 `bug_found` keep their old rule (no detail) and are ignored by the alien projection.

## `test_result` (new kind, v2 only)

```json
{ "source": "game", "outcome": "ok", "sol": 4,
  "results": [ { "test": "ReaderTests.EmptyFile", "result": "red" },
               { "test": "ReaderTests.Other", "result": "green" },
               { "test": "FarmTests.OffByOne", "result": "red", "bug": "b2" } ] }
```

- `source`: `agent` or `game` (the writer's claim; not checked against the actor).
- `outcome`: `ok` or `unreadable`. `unreadable` requires `results` to be an empty array.
- `sol`: optional whole number, 0 or more.
- `results[].test`: 1-256 chars, non-blank. `results[].result`: `red` or `green`. `results[].bug`: optional, only with `red`; 1-64 chars.

## `alien_closed` (new kind, v2 only)

`detail`: `{ "alien": "<alien id>", "reason": "lost" }`. `reason` must be `lost`. `alien` is 1-128 chars, non-blank. Written by the game with actor `commander` and agent `Colony`.

## Views

`v_latest_per_agent`, `v_latest_per_agent_feature`, `v_on_feature` and `v_in_worktree` skip kinds `test_result` and `alien_closed`.
