# Contract: anonymous presence in the colony JSON and the hook report

## Colony JSON, top level `anonymous_presence` (optional)

Absent when no anonymous agent is present; an older reader ignores it, a newer reader treats absence as empty.

```json
"anonymous_presence": [
  {
    "anonymous": true,
    "name": "general-purpose",
    "label": "general-purpose",
    "worktree": "C:\\repo\\.claude\\worktrees\\agent-a1",
    "branch": "worktree-agent-a1",
    "state": "working",
    "animation": "welding",
    "place": "farm",
    "file": "src/MarsTown.Scene/TextFit.cs",
    "at_house": false,
    "inside_building": false,
    "walk": { "from": "colony-center", "to": "farm", "started_at": "2026-12-22T07:08:49Z", "ends_at": "2026-12-22T07:08:59Z", "reason": "arrival" },
    "since": "2026-12-22T07:08:49Z",
    "live": true
  }
]
```

- `name` and `label` are text for hover only; `place` is a place id; `file` only when `place` is `farm` and the report gave a usable file.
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
