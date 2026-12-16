# Contract: report template version 2 (what this feature uses from 002)

Built and accepted in 002 (Done, templates v1 and v2). The one definition is [../../002-colony-store/contracts/template-v2.md](../../002-colony-store/contracts/template-v2.md); this feature defines nothing of its own and builds no store code.

What this feature reads, with the exact rules there:

- `bug_found` (v2): `detail.count` and `detail.bugs` (4.1): `id` 1-64, `description` at most 500, optional `test` 1-256.
- `test_result` (v2 only): `source` (`agent` or `game`), `outcome` (`ok` or `unreadable`), optional `sol`, `results[]` (4.2). Written by an agent, or by the game's Start new day (008) as `commander` with agent `MarsTown`.
- `alien_closed` (v2 only): `detail` `{ "alien": "<alien id>", "reason": "lost" }` (4.3); written by this feature's `LostAlienCloser` with actor `commander`, agent `MarsTown`.
- `started` and `done` by Floyd (v1 kinds) start and end a hunt.
- The presence views skip `test_result` and `alien_closed` (section 7).
- Version 1 `bug_found` (no detail) stays valid and is ignored by the alien projection.

What the game's run records (008): one `test_result` per good Start new day, `source` `game`, `sol`, and `results`: every red result plus the green results of tracked tests (changed by this feature, research R13, tasks T018-T019; at most 200 results, names over 256 characters left out).
