# Contract: desk actions

Called through the library (`DeskActions`), and through `marstown act` (003) for Watney and agents. Input: actor, action, arguments, `confirmed`. Action names are 003's kebab-case permission rows (`mark-planned`); the spec directory is passed as `feature`, as in 003's `act` input. Output: JSON `{"status":..., "reason":..., "ticker":...}`.

| Action (permission row) | Arguments | Allowed actors | Confirmation |
|---|---|---|---|
| `mark-planned` | `feature` (spec directory name) | commander | yes |
| `back-to-draft` | `feature` | commander | yes |
| `ask-question` | `text`, `feature?` | agent, commander | no |
| `answer-question` | `question_id`, `text` | commander | no |
| `approve-merge`, `reject-merge`, `defer-merge` | `request_id`, `reason?` | commander | yes |

Results: `done`, `unchanged`, `refused` (actor not allowed: the ticker line is Watney declining and names action and actor; a refusal event is recorded by 003; nothing else changes), `rejected` (an invalid request from an allowed actor; the spec's "refused with a reason" for a missing spec, not Watney declining; reason: spec missing, no Status line, question or request unknown, already handled), `needs_confirmation` (reason names what will change; nothing changes).

The desk never runs git. `mark-planned` and `back-to-draft` write the `Status` line of `specs/<spec>/spec.md` and a `spec_status` event; the file change is left uncommitted.

Desk JSON section: `{"desk":{"nothing_waiting":false,"beacons":[{"kind":"draft-spec","label":"Draft specs","count":2,"items":[{"subject":"...","raised_by":"...","raised_at":"...","deferred":false,"text":"..."}]}]}}`, beacons in registration order, items oldest first.
