# Contract: desk actions

Called through the library (`DeskActions`), and through `marstown act` (003) for every actor: 003's `ActionService` checks the table and hands the desk's rows to `DeskActHandlers` (decision of 2026-12-16). The act input adds `agent` (an agent's name, required for actor `agent`), `question_id`, `request_id`, `reason` and `confirmed`; `mark-planned` stays 003's own action. A refused or rejected action exits 1. Input: actor, action, arguments, `confirmed`. Action names are 003's kebab-case permission rows (`mark-planned`); the spec directory is passed as `feature`, as in 003's `act` input. Output: JSON `{"status":..., "reason":..., "ticker":...}`.

| Action (permission row) | Arguments | Allowed actors | Confirmation |
|---|---|---|---|
| `mark-planned` | `feature` (spec directory name) | commander | yes |
| `back-to-draft` | `feature` | commander | yes |
| `ask-question` | `text`, `feature?` | agent, commander | no |
| `answer-question` | `question_id`, `text` | commander | no |
| `approve-merge`, `reject-merge`, `defer-merge` | `request_id`, `reason?` | commander | yes |

Results: `done`, `unchanged`, `refused` (actor not allowed: the ticker line is Watney declining and names action and actor; a refusal event is recorded by 003; nothing else changes), `rejected` (an invalid request from an allowed actor; the spec's "refused with a reason" for a missing spec, not Watney declining; reason: spec missing, no Status line, question or request unknown, already handled), `needs_confirmation` (reason names what will change; nothing changes).

The desk never runs git. `mark-planned` and `back-to-draft` write the `Status` line of `specs/<spec>/spec.md` and a `spec_status` event; the file change is left uncommitted.

Desk JSON section: `{"desk":{"nothing_waiting":false,"notes":[],"beacons":[{"kind":"draft-spec","place":"data-core","label":"Draft specs awaiting Planned","count":2,"items":[{"ref":"004-map-ui-shell","subject":"...","raised_by":"...","raised_at":"...","deferred":false,"text":"...","note":null}]}]}}`, beacons in registration order, items oldest first (unknown times first). `ref` is what an action names: the spec directory name, or the question or request event id. `note` remarks on one item (a spec shown as Draft because its status line is missing). `notes` says what the desk cannot show (the colony store is missing or unreadable). A question's `subject` is one line of at most 80 characters; `text` is the full text. (`ref`, `note` and `notes` added while building T011, 2026-12-16.)

## Amendment (2026-12-16): beacons on the map

- Each `desk.beacons[]` entry has `place` (string, a place id): `data-core` for `draft-spec`, `question`, `merge` and any kind that names none; `review-office` for `xavier-suggestion`; `audit-office` for `scrooge-finding`. The scene draws the beacon over that place, or over `data-core` when the place is not drawn. Old readers ignore the key.
- The actions, results, permission rows and the `marstown act` form are unchanged. The panel calls the same `DeskPanelSession` (`confirmed: false` first, `true` after Confirm).
- Removed from the Game (after the developer approves the new images): the desk screen (`DeskPanel`), the D key, the label "Colony center - the developer's desk". Not removed: any library member in `MarsTown.Desk`.
- The beacon's name label, tooltip, hit area and keyboard rules are the scene's (spec FR-015 to FR-020), not in the JSON.
