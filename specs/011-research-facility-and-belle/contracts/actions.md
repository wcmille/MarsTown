# Contract: house, facility and download actions

These are handlers registered with feature 3's `act` (JSON in, JSON out through the `marstown` command and the library). Every call has an `actor` (`commander`, `watney` or `agent`); all five actions are commander-only. Results are one JSON document.

Common results:

- Done: `{"status":"done","action":"build-house","message":"Built house Ada"}`
- Refused: `{"status":"refused","action":"...","actor":"agent","reason":"..."}`. For a non-developer actor the reason is the permission refusal and the display is Watney declining (feature 3). Nothing changes.
- Confirm (demolish only, without `confirm`): `{"status":"confirm","action":"demolish-house","agent":"Ada","text":"...","items":[{"kind":"definition","path":".claude/agents/ada.md","effect":"removed"},{"kind":"table_row","path":"docs/Characters.md","effect":"removed"},{"kind":"notes","path":"docs/..._Notes_Ada.md","effect":"archived","to":"docs/lessons/Ada/2026-12-16-archived-notes.md"}],"working":false,"can_proceed":true}`

## build-house

Input: `{"actor":"commander","name":"Ada","job":"Code review","workplace_type":"farm"}`

Refused when: actor is not commander; name empty, invalid, or in use; name is `Belle`; workplace type not in the place registry or `colony center`; job blank; `docs/Characters.md` has no table or `.claude/agents/` is missing. Nothing is created on a refusal or a failure.

## demolish-house

Input: `{"actor":"commander","name":"Ada","confirm":false}`. With `confirm` false (or absent) it returns `confirm` or `refused` and changes nothing. With `confirm` true it recomputes the plan and executes it.

Refused when: actor is not commander; no such house (Watney is named in the reason: not a named agent); the agent is Picard (always at the colony center); the agent is working (also stated in the confirmation, with `can_proceed` false).

## build-facility

Input: `{"actor":"commander"}`. Creates `research/README.md` and Belle's definition, notes and table row. Refused when: not commander; `research/` exists; Belle's name in use; table or agents folder missing.

## demolish-facility

Input: `{"actor":"commander","confirm":false}`. Same two-call shape as demolish-house. Refused when: not commander; facility is locked; Belle's house stands (reason: her house must be demolished first).

## approve-download

Input: `{"actor":"commander","download_id":"arXiv:2401.01234"}`. Stores the approval event (data-model). Refused when: not commander; id empty. Approving an id that has no pending request is allowed (the approval simply matches nothing yet).

## Queries (library, also in the colony JSON)

- `ResearchFacility.State(folder)` returns `locked` or `built`; the colony JSON carries the research-facility place with `state`.
- `DownloadApprovals.Pending(history)` returns the pending download ids; the colony center beacon `download-approval` carries them.
