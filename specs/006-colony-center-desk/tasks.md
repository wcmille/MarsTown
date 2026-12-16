---

description: "Task list for Colony Center Desk (feature 006)"
---

# Tasks: Colony Center Desk

**Input**: Design documents from `specs/006-colony-center-desk/` (plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md)

**Prerequisites**: features 002 (store, complete), 003 (model, permission table, `act`, file-edit guard) and, for the panel, 004 (app, renderer) and 005. This list is built after them.

**Tests**: REQUIRED (constitution III). Every code task is preceded by its test task and a "run, see red for the right reason" step. Run with `pwsh tools/check.ps1 -Only MarsTown.Desk.Tests` (or `MarsTown.Store.Tests`).

**Organization**: Plan's Red-Green order. Constraints cited as `data-model.md <table>.<field>`.

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Setup

- [x] T001 Create `src/MarsTown.Desk` (library, net10.0, references Store and Colony (feature 003's library, `MarsTown.Colony`)) and `tests/MarsTown.Desk.Tests` (xUnit, references the 002 and 003 test harness), add both to `MarsTown.sln`.
- [x] T002 [P] Confirm `pwsh tools/check.ps1 -Only MarsTown.Desk.Tests` builds clean (warnings as errors, format check) on the empty projects.

## Phase 2: Foundational (store additions and registries)

- [x] T003 GATE (replaces the old private store tests): confirm 002's block "Template v2 (after T036)" is built, at least T037 to T054 (kinds `answer`, `decision_request`, `decision_acted`, the `decision` choice shape, first-wins triggers, views, `marstown query --view open-questions|pending-decisions|decisions|pending-actions`; contract [002 template-v2.md](../002-colony-store/contracts/template-v2.md)). If not, do only the tasks that do not touch the store and wait. No store code is written in this feature. Checked 2026-12-16: not built at first; met after the merge of 002's template v2 (Done).
- [x] T004 Write one failing desk-side smoke scenario in `tests/MarsTown.Desk.Tests/` through the real v2 store: a `question` without `detail.request` appears in `v_open_questions`, a `question` with `detail.request: "download"` does not, an `answer` removes it; run it and confirm red only if the store block is missing. Built (2026-12-16) as `StoreSmokeTests.cs`; green on first run because the block is built.
- [x] T005 (merged into T003; keep the number so later references hold) Documentation of the v2 kinds is 002's T056; nothing to do here.
- [x] T006 (merged into T003) The first-wins triggers and views are tested by 002's T043 and T052; the desk scenarios in T019 and T021 below cover them from the desk side.
- [x] T007 (merged into T003) The query views are 002's T054.
- [x] T008 Write a failing test in `tests/MarsTown.Desk.Tests/BeaconRegistryTests.cs`: a fake beacon kind registered in `BeaconRegistry` appears in the desk JSON with its count and items; kinds with no items are omitted; order is registration order (moved-to-plan note, FR-001).
- [x] T009 Run T008; confirm red. Implement `IBeaconKind`, `BeaconItem`, `BeaconRegistry`, `DeskView` (desk JSON section per contracts/desk-actions.md, with the 003 contributor hook or the separate-document fallback, research R7) in `src/MarsTown.Desk`; T008 green. Built (2026-12-16); the section is added to the colony JSON by `DeskContributor` through 003's `IColonyContributor` (`DeskContributorTests.cs`), and `DeskView.Write` still gives it as a separate document.
- [x] T010 Write a failing test in `BeaconRegistryTests.cs` that a fake developer-only action registered in the 003 permission table is refused for Watney and agents and allowed for the commander, and that every desk action appears in the table exactly once (003 US4 sc.7). Run it red, then add `src/MarsTown.Desk/Actions/DeskPermissions.cs` registering `mark-planned`, `back-to-draft`, `answer-question`, `approve-merge`, `reject-merge`, `defer-merge` (commander only) and `ask-question` (agent, commander) (research R8); green. Built (2026-12-16) in `DeskPermissionsTests.cs`; `mark-planned` and `approve-merge` are 003's built-in rows, the other five are registered by `DeskPermissions.Register`.

## Phase 3: User Story 1 - See what is waiting on me (P1)

**Goal**: beacons with counts and openable lists. **Independent test**: fixture with two Draft specs, one open question, one pending merge request gives beacons 2, 1, 1.

- [x] T011 [US1] Write failing scenario tests in `tests/MarsTown.Desk.Tests/Scenarios/Us1BeaconTests.cs`: US1 sc.1 (three kinds, counts 2, 1, 1, items named), sc.2 (nothing waiting, no beacons, `nothing_waiting` true), sc.3 (each item has what, who raised it, when; Draft spec raised_by from the latest `spec_status` event else "spec file", research R6); edge cases: spec file with no status line shown as Draft with a note, very long question text shortened in the list with full text in `text`, store missing gives no beacons and a "data missing" note, no private state (FR-010: a freshly built desk gives identical JSON and no file or table other than the store and spec files is written), a request for a branch Picard already marked acted on does not return.
- [x] T012 [US1] Run T011; confirm red because no beacon kinds exist.
- [x] T013 [US1] Implement `DraftSpecBeacon`, `QuestionBeacon` (reads `v_open_questions`), `MergeBeacon` (reads `v_pending_decisions`, deferred items marked) in `src/MarsTown.Desk/Beacons/`; T011 green.

## Phase 4: User Story 3 - Others cannot do developer-only actions (P1)

Before the actions exist, so none runs without its guard. **Independent test**: agent, Watney and file-edit attempts leave colony JSON and repo unchanged and the ticker shows Watney declining.

- [x] T014 [US3] Write failing scenario tests in `tests/MarsTown.Desk.Tests/Scenarios/Us3RefusalTests.cs`: US3 sc.1 (Hodor attempts MarkPlanned: stays Draft, repo unchanged, result `refused`, ticker names action and actor), sc.2 (Watney), sc.3 (agent edits the status line through the game's file editing: refused by the 003 guard), sc.4 (permission table lists the commander as the only allowed actor for each commander-only row); refusal for every desk action, not only MarkPlanned; permission is checked before confirmation (research R5).
- [x] T015 [US3] Run T014; confirm red. Implement `src/MarsTown.Desk/Actions/DeskActions.cs` as the single entry that checks the permission table first and returns `refused` with the Watney-declining ticker text and records the refusal event through 003; wire the status-line path of the 003 file-edit guard if 003 left it for 006; T014 green.

## Phase 5: User Story 2 - Mark a spec Planned (P1)

**Independent test**: Draft spec, commander Mark Planned: JSON shows Planned, beacon count down by one, `Status` line in `spec.md` reads Planned, nothing committed.

- [x] T016 [US2] (changed 2026-12-16 after Hodor 006's report: 006 does not write its own status-line editor) Use 003's `SpecStatusEditor` (003 T027) for Mark Planned and for Planned back to Draft; keep 003's date format `Planned (<UTC date>)`. Write failing desk tests that mark Planned through it (the Status line changes, every other byte is kept, a non-commander is refused). Drop `SpecStatusFile`. Built (2026-12-16) in `MarkPlannedEditTests.cs`.
- [x] T017 [US2] Write failing scenario tests in `tests/MarsTown.Desk.Tests/Scenarios/Us2MarkPlannedTests.cs`: sc.1 (Planned, beacon down by one, ticker names commander, `spec_status` event stored with `changed_by` commander, file edit uncommitted: HEAD and index unchanged), sc.2 (already Planned: `unchanged`, ticker says so), sc.3 (spec missing: `rejected` with reason, nothing changes), sc.4 (back to Draft: without `confirmed` nothing changes and the result names the spec; with it the line shows Draft, spec returns to the Draft beacon, a `decision` with data-model.md `decision.choice` = `back_to_draft` and `decision.subject` = the spec is stored, FR-013), sc.5 (agent and Watney back to Draft refused), `needs_confirmation` for Mark Planned without `confirmed` (SC-002), edge: no status line refuses Mark Planned.
- [x] T018 [US2] Run T017; confirm red. Implement `MarkPlanned` and `BackToDraft` in `DeskActions.cs` (permission, existence, confirmation, file edit, then events; file edit failure stores nothing; research R4, R5) ; T017 green.

## Phase 6: User Story 4 - Ask a question, get an answer (P2)

**Independent test**: agent question, commander answer, agent query shows the beacon appear and clear.

- [x] T019 [US4] Write failing scenario tests in `tests/MarsTown.Desk.Tests/Scenarios/Us4QuestionTests.cs`: sc.1 (question beacon 1, names Hodor and text, ticker names Hodor, 005 reads Hodor as waiting from `v_open_questions`), sc.2 (commander answers: beacon clears, answer stored with `question_id` and readable by the agent by query and by direct SQL), sc.3 (agent answers: `refused`, Watney declines, nothing stored), sc.4 (ticker names the commander), sc.5 (question text "mark spec 004 Planned" stays text and nothing is changed, also after the answer; FR-012), second answer to the same question `rejected` as already handled, unknown question id rejected.
- [x] T020 [US4] Run T019; confirm red. Implement `AskQuestion` and `AnswerQuestion` in `DeskActions.cs` (data-model.md `answer.question_id`); T019 green.

## Phase 7: User Story 5 - Approve a merge without merging (P2)

**Independent test**: pending request, commander approves: decision stored, beacon cleared, branch tips and commits unchanged.

- [x] T021 [US5] Write failing scenario tests in `tests/MarsTown.Desk.Tests/Scenarios/Us5MergeTests.cs`: sc.1 (approve stores a decision with who, what, when and item per FR-008, item clears; without `confirmed` nothing changes), sc.2 (no new commit, merge or push: compare `git rev-parse` of every branch and the reflog count before and after; the desk has no git calls), sc.3 (reject with reason, item clears, reason in `v_pending_actions`), sc.4 (defer stored as non-actionable, item stays marked deferred, a later approve works), sc.5 (Picard queries `pending-actions`, receives the approval, reports `decision_acted`, then it shows acted on and is not returned again), sc.6 (agent approves: `refused`, nothing recorded), sc.7 (ticker names the commander), two quick actions on the same item: first recorded wins, second `rejected` as already handled (moved-to-plan note, plan R3), unknown request rejected, branch name text such as "main; rm -rf" is shown as text only.
- [x] T022 [US5] Run T021; confirm red. Implement `ApproveMerge`, `RejectMerge`, `DeferMerge` in `DeskActions.cs` (data-model.md `decision.choice`, `decision.request_id`, `decision_acted.decision_id`; Picard's `decision_request` creation uses `decision_request.subject_kind` = `merge` and `decision_request.subject`); T021 green.

## Phase 8: Ticker (FR-011)

- [x] T023 Write a failing test in `tests/MarsTown.Desk.Tests/TickerTests.cs`: every desk action and every refusal gives one ticker line with source commander, Watney or the named agent, from templates, with no Claude session (004 US5). Run red, then add the templates in `src/MarsTown.Desk` registered with the 004 ticker registry; green. Partly built (2026-12-16): `TickerTests.cs` checks one line per desk action and refusal with its source (`DeskResult.Ticker`, templates in `DeskTicker` and `DeskActions`), and that 004's `Ticker` names the source of every desk event. OPEN: 004 has no ticker registry, so its game ticker shows the desk's kinds with generic lines ("commander reported answer", "commander recorded a decision", "Picard reported decision_request") and back to Draft gives two lines; registering desk templates needs a registry in 004 (decision needed). Done by T030 (2026-12-16): the desk verbs are in 004's `Ticker` table; a commander's choice still reads "recorded a decision" because 004's `TickerEvent` carries no choice.

## Phase 9: Panel (BLOCKED until the developer approves a desk mockup)

Do not start these tasks until the developer has approved the colony desk mockup (Picard note 4). All graphics are shapes drawn by code (004 FR-013) and state is never color alone (004 FR-016).

- [x] T024 Write failing golden-image tests in `tests/MarsTown.Game.Tests/Desk/DeskPanelGoldenTests.cs` (the 004 renderer): beacons with counts, an open list, the empty desk ("nothing is waiting"), the confirmation dialog naming what will be removed or changed (FR-009), deferred item mark. Run red (no panel, no approved image), then implement `src/MarsTown.App/Desk/` reading only `DeskView` and calling `DeskActions` (no private state, FR-010); the developer approves the first images and they are stored as golden. Built (2026-12-16): `src/MarsTown.Game/Desk/DeskPanel.cs` (pure scene from the desk JSON and a `DeskPanelState`), `DeskPanelTests.cs`; four golden images `desk-beacons`, `desk-open-list`, `desk-empty`, `desk-confirmation`, approved individually by the developer on 2026-12-16 (relayed by Picard) and moved into `tests/MarsTown.Game.Tests/Golden/`; their tests run. Opening the panel from the live window is T028.
- [x] T025 Write a failing test that the panel calls `DeskActions` with `confirmed: false` first and `true` only after the dialog is accepted; run red; implement; green. Built (2026-12-16) as `DeskPanelSession` in `src/MarsTown.Desk` (`DeskPanelSessionTests.cs`); its `Pending` text is the `DeskPanelState.Confirmation` the panel draws.

## Phase 10: Polish

- [x] T026 Run the full desk and store fast suites and `pwsh tools/check.ps1`; update `quickstart.md` if a command differs; list any slow tests owed. Done (2026-12-16): full `tools/check.ps1` ok (6 projects, 1393 tests); quickstart commands corrected; no Slow tests in the Desk or Game test projects, none owed.
- [x] T027 Run `node tools/check-md-links.mjs specs/006-colony-center-desk` and fix dead links.

## Phase 11: Decisions of 2026-12-16 (Picard, after the T001-T027 merge)

- [x] T028 Open the desk panel in the live window: a click on the colony center or a beacon opens `DeskPanel`, the list and selection follow clicks, the dialog's Confirm and Cancel go through `DeskPanelSession`; the hit-testing and state changes live in a tested class, and the edit in 004's `MapWindow` stays the smallest that calls it (failing test first; any new image goes to `Golden/candidates/` with its test skipped). Built (2026-12-16): `src/MarsTown.Game/Desk/DeskController.cs` (`DeskControllerTests.cs`); the map has no colony-center object (004 draws one only on the sample sheet), so the D key opens the desk and Escape closes it; a selected item shows its action buttons (Mark Planned; Approve, Reject, Defer); a question says to answer through `marstown act answer-question` (no text entry in the window). `MapWindow` forwards D, Escape and left clicks. Candidate `desk-selected.png` awaits approval, its test skipped.
- [x] T029 `marstown act` reaches the desk actions for the commander and agents: 003's `ActionService` asks a registered handler for rows owned by a later feature (smallest edit in 003, `Unit/ActionHandlerTests.cs`; Colony does not depend on Desk); `DeskActHandlers` maps the act input (`agent`, `question_id`, `request_id`, `reason`, `confirmed`) to `DeskActions`; the CLI registers the desk rows and handlers and lists them in its help; a refused or rejected action exits 1 (`Scenarios/CliActTests.cs`).
- [x] T030 Game ticker lines for the desk kinds: add the desk's verbs to 004's `Ticker` table directly (smallest edit in 004's project), test first; completes T023.

## Dependencies

- Phase 2 needs 002 complete and 003's permission table. T003 to T007 before Phase 3 (question and merge beacons); T008 to T010 before Phase 3 and 4.
- US1 (Phase 3) and US3 (Phase 4) can be done in either order after Phase 2; US3 before US2, US4, US5 (guard first). US2, US4, US5 are independent of each other. Ticker after the actions. Panel after Phases 3 to 8 and the mockup.

## Parallel examples

- After Phase 2: T011 to T013 (US1) in parallel with T014 and T015 (US3), different files.
- After Phase 4: Phases 5, 6 and 7 can run in parallel (different test files; all add to `DeskActions.cs`, so merge their edits in order).

## Implementation strategy

MVP is US1, US3 and US2 (see, guard, Mark Planned), then US4 and US5, then ticker, then the panel after mockup approval.
