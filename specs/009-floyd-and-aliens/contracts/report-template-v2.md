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

## Amendment 2026-12-16: the fix commit (US6, R18) - asked of 002

002 section 4.2 gains one optional result field: `detail.results[].commit` (a string of 7 to 64 hex characters, allowed only with `result` `green`; rejected with `red`). Floyd reports it after committing the fix. 009 reads it as the alien's fix commit. The store change, its tests and the line in `docs/colony-report-template.md` are tasks T059 and T060 of 009 (002 itself stays Done; its History gets one line). Line for `docs/Agent_Project.md`, after the Floyd `test_result` line, added by T069 once the store accepts the field: "Commit each fix, then report its `green` result with `commit` set to the output of `git rev-parse HEAD`; the game hides the alien's body when that commit is on main."
