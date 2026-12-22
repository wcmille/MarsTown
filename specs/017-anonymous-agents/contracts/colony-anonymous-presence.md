# Contract: anonymous presence in the colony JSON and the hook report

## Colony JSON, top level `anonymous_presence` (optional)

Absent when no anonymous agent is present; an older reader ignores it, a newer reader treats absence as empty.

```json
"anonymous_presence": [
  {
    "agent": "general-purpose",
    "worktree_path": "C:\\repo\\.claude\\worktrees\\agent-a1",
    "branch": "worktree-agent-a1",
    "state": "walking",
    "animation": "walking",
    "place": "farm",
    "at_house": false,
    "inside_building": false,
    "walk": { "from": "colony-center", "to": "farm", "started_at": "2026-12-22T07:08:49.000Z", "ends_at": "2026-12-22T07:08:59.000Z", "reason": "arrival", "to_file": "src/MarsTown.Scene/TextFit.cs" },
    "since": "2026-12-22T07:08:49.000Z",
    "live": true,
    "note": null,
    "label": "general-purpose",
    "anonymous": true,
    "name": "general-purpose",
    "file": "src/MarsTown.Scene/TextFit.cs",
    "agent_id": "a1b2c3"
  }
]
```

- Each row is the 005 presence row JSON (the same keys, in the same order) followed by `anonymous` (true), `name` (null for a helper with no usable name), `file` and `agent_id` (each only when set).
- `name` and `label` are text for hover only; `place` is a place id; `file` only when `place` is `farm` and the report gave a usable file. A walk from or to a plot names the plot's file in `walk.from_file` or `walk.to_file`.
- `state` is never `sleeping`; `at_house` is always false.
- Named agents' `agents[].presence` is unchanged.

## Report from an anonymous agent (store, template 2, nothing new)

```json
{"template_version":2,"actor":"agent","agent":"general-purpose","kind":"progress","feature":"008-farm-and-sols","detail":{"file":"src/MarsTown.Scene/TextFit.cs","agent_id":"a1b2c3"}}
```

- `detail.file`: optional, a relative path inside the repository; anything else is ignored by the game, never opened or run.
- `detail.agent_id`: optional, 1 to 64 characters of `[A-Za-z0-9_-]`; two helpers of one name in one worktree are two figures only when this is given.
- The store accepts both because `started` and `progress` have no detail rules.

## Hook report (marstown-hook.ps1)

For an agent type with no definition file: `{"template_version":2,"actor":"agent","agent":"<lowercase name>","kind":"started"|"done","message":"<name> started (reported by the MarsTown hook)","detail":{"agent_id":"<id>"}}` (the `detail` only when the input has a usable `agent_id`). A path-like or illegal `agent_type` reports as `anonymous`; the raw text is never sent.
