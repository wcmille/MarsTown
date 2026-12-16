# Contract: house, facility and download actions

These are handlers registered with feature 3's `act` (JSON in, JSON out through the `marstown` command and the library). Every call has an `actor` (`commander`, `watney` or `agent`); all five actions are commander-only. Results are one JSON document. Nothing is deleted or moved by any action: demolish records a `destroyed` state event (data-model.md) and the game hides the house.

Common results:

- Done: `{"status":"done","action":"build-house","message":"Built house Ada"}`
- Refused: `{"status":"refused","action":"...","actor":"agent","reason":"..."}`. For a non-developer actor the reason is the permission refusal and the display is Watney declining (feature 3). Nothing changes.
- Needs confirmation (demolish only, without `confirmed`): `{"status":"needs_confirmation","action":"demolish-house","agent":"Ada","text":"...","items":[{"kind":"definition","path":".claude/agents/ada.md","effect":"kept"},{"kind":"table_row","path":"docs/Characters.md","effect":"kept"},{"kind":"notes","path":"docs/..._Notes_Ada.md","effect":"kept"}],"working":false,"can_proceed":true}`. The text names the agent, says the house will be destroyed and hidden, lists the kept files, says nothing is deleted and that building it again restores the house. If the notes file does not exist the item is omitted and the text says so.

## build-house

Input: `{"actor":"commander","name":"Ada","job":"Code review","workplace_type":"farm"}`

First build: creates the three artifacts, then records a house `built` event. Rebuild (the name's house is `destroyed`): creates nothing, ignores `job` and `workplace_type`, records a house `built` event, and the result has `"rebuilt":true`.

Refused when: actor is not commander; name empty, invalid, or in use by a house that is not destroyed; name is `Belle`; (first build) workplace type not in the place registry or `colony center`, or job blank; `docs/Characters.md` has no table or `.claude/agents/` is missing (first build). Nothing is created or recorded on a refusal or a failure.

## demolish-house

Input: `{"actor":"commander","name":"Ada","confirmed":false}`. With `confirmed` false (or absent) it returns `needs_confirmation` or `refused` and changes and records nothing. With `confirmed` true it recomputes the plan and records a house `destroyed` event; no file is touched.

Refused when: actor is not commander; no such house, or it is already destroyed (Watney is named in the reason: not a named agent); the agent is Picard (always at the colony center); the agent is working (also stated in the confirmation, with `can_proceed` false).

## build-facility

Input: `{"actor":"commander"}`. Creates what is missing among `research/README.md` and Belle's definition, notes and table row, then records a facility `built` event and a house `built` event for Belle. Refused when: not commander; the facility is built (including a `research/` folder with no events); first-build creation fails (nothing is left); table or agents folder missing and Belle's files are absent.

## demolish-facility

Input: `{"actor":"commander","confirmed":false}`. Same two-call shape as demolish-house; the confirmation names the facility and says `research/` and Belle's files are kept. Confirm records a facility `destroyed` event. Refused when: not commander; the facility is locked; Belle's house stands (reason: her house must be demolished first).

## approve-download

Input: `{"actor":"commander","download_id":"arXiv:2401.01234"}`. Stores the approval event (data-model). Refused when: not commander; id empty. Approving an id that has no pending request is allowed (the approval simply matches nothing yet).

## Queries (library, also in the colony JSON)

- `HouseStates.Of(history)` returns each house's state (`built`, `destroyed`); the colony JSON hides destroyed houses and their agents.
- `ResearchFacility.State(folder, history)` returns `locked` or `built`; the colony JSON carries the research-facility place with `state`.
- `DownloadApprovals.Pending(history)` returns the pending download ids; the colony center beacon `download-approval` carries them.
