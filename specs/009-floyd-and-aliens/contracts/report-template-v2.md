# Contract: report template version 2 (additions to feature 2)

Replaced by the one consolidated v2: [../../002-colony-store/contracts/template-v2.md](../../002-colony-store/contracts/template-v2.md). This feature no longer defines its own v2 and builds none of it (002's block "Template v2 (after T036)" does).

What this feature uses from it, with the exact rules there:

- `bug_found` (v2): `detail.count` and `detail.bugs` (4.1), same shape as this feature's first draft (`id` 1-64, `description` at most 500, optional `test`).
- `test_result` (new, v2 only): `source`, `outcome`, optional `sol`, `results[]` (4.2), same shape as the first draft.
- `alien_closed` (new, v2 only): `detail` `{ "alien": "<alien id>", "reason": "lost" }` (4.3). Written with actor `commander` and agent `MarsTown` (the first draft said `Colony`; `MarsTown` is the one reserved game name, section 5).
- The presence views skip `test_result` and `alien_closed` (and `answer`, `decision_acted`, `resolved`) (section 7).
- Version 1 `bug_found` (no detail) stays valid and is ignored by the alien projection.
