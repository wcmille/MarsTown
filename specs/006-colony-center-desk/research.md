# Research: Colony Center Desk

Decisions are made unless marked PROPOSAL; proposals are for the developer.

## R1 Library split
- **Decision**: new headless `MarsTown.Desk`; panel in `MarsTown.Game/Desk/`.
- **Rationale**: FR-010 and the vision: headless first, UI reads it. Later features add beacon kinds and actions by registering.
- **Alternatives**: put desk code in `MarsTown.Colony` (003; would grow it with feature-specific actions).

## R2 Storage of questions, decisions and acted-on marks (PROPOSAL P1, cross-feature)
- **Recommendation**: add three kinds to the 002 store (`answer`, `decision_request` (Picard creates the pending item), `decision_acted` (Picard reports the merge done)) and give the existing `decision` kind the commander's-choice detail. `question` already exists in v1. Open, answered, pending and acted-on states are derived by views (`v_open_questions`, `v_pending_decisions`, `v_decisions`, `v_pending_actions`). This is now part of the one consolidated v2, [002 contracts/template-v2.md](../002-colony-store/contracts/template-v2.md) (reconciliation, 2026-12-16); this feature builds none of it.
- **Rationale**: 002 events are append-only and constraint-checked, also for direct inserts, so agents can read answers by plain SQL (spec assumption). An "acted-on flag" that is updated in place would break append-only; deriving it from a later event keeps it.
- **Alternatives**: a mutable `decisions` table beside `events` (breaks 002's append-only guarantee, second schema to protect); JSON files in the repo (not queryable, not shared across worktrees).
- **Impact**: 002 is In progress and fixes template v1 kinds (A4: "new kinds need a new template version"); this needs an additive v2 in 002's schema, validator, docs and `--help`. The work is done by the block "Template v2 (after T036)" in 002's tasks.md (T037 to T057); tasks T003 to T007 here only wait for it.

## R3 First recorded wins
- **Decision**: a BEFORE INSERT trigger on `events` refuses an `answer` for a question already answered, and a `decision` (other than defer) for a request already decided, with a message "already handled". A defer does not close the request; a later approve or reject can.
- **Rationale**: the moved-to-plan note (two actions at nearly the same time); the check and insert are in one SQLite statement so there is no race.

## R4 Mark Planned and back to Draft
- **Decision**: `SpecStatusFile` finds the single line matching `^\*\*Status\*\*: ` in `spec.md`, replaces the value (`Draft` or `Planned`) and keeps the rest of the file byte-for-byte (line endings, BOM). Then a `spec_status` event is stored (`detail.status`, `changed_by` = commander) so the store's copy is in step (the status sync of 003 would find no difference). Back to Draft also stores a `decision` event with choice `back_to_draft` (FR-013). File first, event second; if the file edit fails nothing is stored.
- **Rationale**: spec assumption (file is the authority, edit is not a commit).
- **Edge**: no status line: shown as Draft with a note; Mark Planned refused with reason "no Status line". The game does not add the line.

## R5 Confirmation
- **Decision**: every desk action that changes something takes `confirmed: bool`. Without it the result is `needs_confirmation` with a text naming what will change; nothing is changed. Mark Planned, back to Draft and the three merge choices need it (SC-002, FR-009, FR-013); answer and ask do not. The panel shows the text in a dialog and repeats the call with `confirmed: true`.
- Order of checks: permission first (a refused actor is never asked to confirm), then existence, then confirmation.

## R6 Beacon registry
- **Decision**: `IBeaconKind { Name; Label; IReadOnlyList<BeaconItem> List(DeskContext) }` registered in `BeaconRegistry`; order is registration order. Item: kind, subject, raised_by, raised_at, deferred flag, full text. Initial kinds: `draft-spec`, `question`, `merge`. Empty kinds are omitted from the desk JSON (US1 sc.2).
- Draft spec items come from the colony model (003) feature list; raised_by and raised_at come from the latest `spec_status` event for the spec, else "spec file" and no time. **PROPOSAL P3 (minor, recommend accept)**.

## R7 Desk JSON
- **Decision**: a `desk` section (`beacons`: list of `{kind, label, count, items}`, plus `nothing_waiting`) contributed to the colony JSON through a 003 contributor hook. Fallback if 003 offers none: the harness compares a separate desk JSON document. **PROPOSAL P2 (cross-feature, recommend accept)**.

## R8 Permission rows
- **Decision**: actions registered in 003's table, each exactly once: `MarkPlanned`, `BackToDraft`, `AnswerQuestion`, `ApproveMerge`, `RejectMerge`, `DeferMerge` commander-only; `AskQuestion` allowed for agent and commander (Watney may not, she is a voice). 003 names only "approve a merge" as developer-only; reject and defer are added here as separate rows because FR-004 treats them as the same class. Row names are 003's kebab-case style: `mark-planned`, `back-to-draft`, `answer-question`, `approve-merge`, `reject-merge`, `defer-merge`, `ask-question`; the C# method names (`MarkPlanned` and so on) are code, not rows.
- File-edit refusal is 003's guard (FR-013 there); this feature adds a scenario test that exercises it for the status line.

## R9 Ticker
- **Decision**: desk adds ticker templates for the new kinds and for Watney declining; 004 renders. Action text names the source from the event's actor.

## R10 Panel and golden images (PROPOSAL P4)
- **Recommendation**: panel tasks are written but blocked until the developer approves a desk mockup (Picard note 4; colony desk mockup is still to make). Golden images use 004's renderer; no new package.
- **Alternatives**: draw the panel before approval (breaks Hodor's rule).

## R11 Data not instructions
- All SQL parameterized; text from questions, answers and decisions is rendered as text and never parsed, executed or used as a path (FR-012). Branch names in merge items are shown as text only; the desk never calls git (a test asserts branch tips and commits are unchanged).

## R12 Picard's side
- **Decision**: Picard uses the existing `marstown report` for `decision_request` and `decision_acted`, and `marstown query --view pending-actions` for approvals and rejections not yet acted on. No new command.

## Proposals for the developer
- **P1**: template v2 kinds in the 002 store (R2). Recommend accept.
- **P2**: colony-JSON contributor hook and registrable permission table in 003 (R7, R8). Recommend accept.
- **P3**: Draft spec "raised by" from the latest status event (R6). Recommend accept.
- **P4**: panel waits for an approved desk mockup (R10). Recommend accept.
