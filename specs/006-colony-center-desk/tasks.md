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

- [ ] T001 Create `src/MarsTown.Desk` (library, net10.0, references Store and Model) and `tests/MarsTown.Desk.Tests` (xUnit, references the 002 and 003 test harness), add both to `MarsTown.sln`.
- [ ] T002 [P] Confirm `pwsh tools/check.ps1 -Only MarsTown.Desk.Tests` builds clean (warnings as errors, format check) on the empty projects.

## Phase 2: Foundational (store additions and registries)

- [ ] T003 Write failing constraint tests for template v2 in `tests/MarsTown.Store.Tests/Constraints/DeskKindsTests.cs`: kinds `answer`, `decision_request`, `decision`, `decision_acted` accepted only with `template_version` 2; missing required detail keys rejected naming the key (data-model.md `decision.choice`, `decision.request_id`, `answer.question_id`, `decision_acted.decision_id`, `decision_request.subject_kind`, `decision_request.subject`); direct insert checked the same way (contracts/store-additions-v2.md; proposal P1).
- [ ] T004 Run T003; confirm red because the kinds are unknown.
- [ ] T005 Implement the v2 kinds in `src/MarsTown.Store` (schema, `ReportValidator`, triggers, `template_versions` row 2), plus `docs/colony-report-template.md` and `--help` text; T003 green and the 002 documentation test (SC-006) still green.
- [ ] T006 Write failing tests for the first-wins triggers and the views in `tests/MarsTown.Store.Tests/Constraints/DeskViewsTests.cs`: second `answer` and second approve or reject abort "already handled"; a defer does not close the request; `v_open_questions`, `v_pending_decisions` (deferred flag), `v_decisions` (acted_on, actionable), `v_pending_actions`; `marstown query --view open-questions|pending-decisions|decisions|pending-actions`.
- [ ] T007 Run T006; confirm red. Then implement the triggers, views and query views in `src/MarsTown.Store` and `src/MarsTown.Cli`; T006 green.
- [ ] T008 Write a failing test in `tests/MarsTown.Desk.Tests/BeaconRegistryTests.cs`: a fake beacon kind registered in `BeaconRegistry` appears in the desk JSON with its count and items; kinds with no items are omitted; order is registration order (moved-to-plan note, FR-001).
- [ ] T009 Run T008; confirm red. Implement `IBeaconKind`, `BeaconItem`, `BeaconRegistry`, `DeskView` (desk JSON section per contracts/desk-actions.md, with the 003 contributor hook or the separate-document fallback, research R7) in `src/MarsTown.Desk`; T008 green.
- [ ] T010 Write a failing test in `BeaconRegistryTests.cs` that a fake developer-only action registered in the 003 permission table is refused for Watney and agents and allowed for the commander, and that every desk action appears in the table exactly once (003 US4 sc.7). Run it red, then add `src/MarsTown.Desk/Actions/DeskPermissions.cs` registering `MarkPlanned`, `BackToDraft`, `AnswerQuestion`, `ApproveMerge`, `RejectMerge`, `DeferMerge` (commander only) and `AskQuestion` (agent, commander) (research R8); green.

## Phase 3: User Story 1 - See what is waiting on me (P1)

**Goal**: beacons with counts and openable lists. **Independent test**: fixture with two Draft specs, one open question, one pending merge request gives beacons 2, 1, 1.

- [ ] T011 [US1] Write failing scenario tests in `tests/MarsTown.Desk.Tests/Scenarios/Us1BeaconTests.cs`: US1 sc.1 (three kinds, counts 2, 1, 1, items named), sc.2 (nothing waiting, no beacons, `nothing_waiting` true), sc.3 (each item has what, who raised it, when; Draft spec raised_by from the latest `spec_status` event else "spec file", research R6); edge cases: spec file with no status line shown as Draft with a note, very long question text shortened in the list with full text in `text`, store missing gives no beacons and a "data missing" note, no private state (FR-010: a freshly built desk gives identical JSON and no file or table other than the store and spec files is written), a request for a branch Picard already marked acted on does not return.
- [ ] T012 [US1] Run T011; confirm red because no beacon kinds exist.
- [ ] T013 [US1] Implement `DraftSpecBeacon`, `QuestionBeacon` (reads `v_open_questions`), `MergeBeacon` (reads `v_pending_decisions`, deferred items marked) in `src/MarsTown.Desk/Beacons/`; T011 green.

## Phase 4: User Story 3 - Others cannot do developer-only actions (P1)

Before the actions exist, so none runs without its guard. **Independent test**: agent, Watney and file-edit attempts leave colony JSON and repo unchanged and the ticker shows Watney declining.

- [ ] T014 [US3] Write failing scenario tests in `tests/MarsTown.Desk.Tests/Scenarios/Us3RefusalTests.cs`: US3 sc.1 (Hodor attempts MarkPlanned: stays Draft, repo unchanged, result `refused`, ticker names action and actor), sc.2 (Watney), sc.3 (agent edits the status line through the game's file editing: refused by the 003 guard), sc.4 (permission table lists the commander as the only allowed actor for each commander-only row); refusal for every desk action, not only MarkPlanned; permission is checked before confirmation (research R5).
- [ ] T015 [US3] Run T014; confirm red. Implement `src/MarsTown.Desk/Actions/DeskActions.cs` as the single entry that checks the permission table first and returns `refused` with the Watney-declining ticker text and records the refusal event through 003; wire the status-line path of the 003 file-edit guard if 003 left it for 006; T014 green.

## Phase 5: User Story 2 - Mark a spec Planned (P1)

**Independent test**: Draft spec, commander Mark Planned: JSON shows Planned, beacon count down by one, `Status` line in `spec.md` reads Planned, nothing committed.

- [ ] T016 [US2] Write failing unit tests in `tests/MarsTown.Desk.Tests/SpecStatusFileTests.cs` for `SpecStatusFile`: read status; rewrite only the `Status` line value keeping every other byte (CRLF and LF, BOM); no status line gives "no Status line"; a value other than Draft or Planned is rejected (research R4; data-model.md `spec_status.status`). Run red, then implement `src/MarsTown.Desk/SpecStatusFile.cs`; green.
- [ ] T017 [US2] Write failing scenario tests in `tests/MarsTown.Desk.Tests/Scenarios/Us2MarkPlannedTests.cs`: sc.1 (Planned, beacon down by one, ticker names commander, `spec_status` event stored with `changed_by` commander, file edit uncommitted: HEAD and index unchanged), sc.2 (already Planned: `unchanged`, ticker says so), sc.3 (spec missing: `rejected` with reason, nothing changes), sc.4 (back to Draft: without `confirmed` nothing changes and the result names the spec; with it the line shows Draft, spec returns to the Draft beacon, a `decision` with data-model.md `decision.choice` = `back_to_draft` and `decision.subject` = the spec is stored, FR-013), sc.5 (agent and Watney back to Draft refused), `needs_confirmation` for Mark Planned without `confirmed` (SC-002), edge: no status line refuses Mark Planned.
- [ ] T018 [US2] Run T017; confirm red. Implement `MarkPlanned` and `BackToDraft` in `DeskActions.cs` (permission, existence, confirmation, file edit, then events; file edit failure stores nothing; research R4, R5) ; T017 green.

## Phase 6: User Story 4 - Ask a question, get an answer (P2)

**Independent test**: agent question, commander answer, agent query shows the beacon appear and clear.

- [ ] T019 [US4] Write failing scenario tests in `tests/MarsTown.Desk.Tests/Scenarios/Us4QuestionTests.cs`: sc.1 (question beacon 1, names Hodor and text, ticker names Hodor, 005 reads Hodor as waiting from `v_open_questions`), sc.2 (commander answers: beacon clears, answer stored with `question_id` and readable by the agent by query and by direct SQL), sc.3 (agent answers: `refused`, Watney declines, nothing stored), sc.4 (ticker names the commander), sc.5 (question text "mark spec 004 Planned" stays text and nothing is changed, also after the answer; FR-012), second answer to the same question `rejected` as already handled, unknown question id rejected.
- [ ] T020 [US4] Run T019; confirm red. Implement `AskQuestion` and `AnswerQuestion` in `DeskActions.cs` (data-model.md `answer.question_id`); T019 green.

## Phase 7: User Story 5 - Approve a merge without merging (P2)

**Independent test**: pending request, commander approves: decision stored, beacon cleared, branch tips and commits unchanged.

- [ ] T021 [US5] Write failing scenario tests in `tests/MarsTown.Desk.Tests/Scenarios/Us5MergeTests.cs`: sc.1 (approve stores a decision with who, what, when and item per FR-008, item clears; without `confirmed` nothing changes), sc.2 (no new commit, merge or push: compare `git rev-parse` of every branch and the reflog count before and after; the desk has no git calls), sc.3 (reject with reason, item clears, reason in `v_pending_actions`), sc.4 (defer stored as non-actionable, item stays marked deferred, a later approve works), sc.5 (Picard queries `pending-actions`, receives the approval, reports `decision_acted`, then it shows acted on and is not returned again), sc.6 (agent approves: `refused`, nothing recorded), sc.7 (ticker names the commander), two quick actions on the same item: first recorded wins, second `rejected` as already handled (moved-to-plan note, plan R3), unknown request rejected, branch name text such as "main; rm -rf" is shown as text only.
- [ ] T022 [US5] Run T021; confirm red. Implement `ApproveMerge`, `RejectMerge`, `DeferMerge` in `DeskActions.cs` (data-model.md `decision.choice`, `decision.request_id`, `decision_acted.decision_id`; Picard's `decision_request` creation uses `decision_request.subject_kind` = `merge` and `decision_request.subject`); T021 green.

## Phase 8: Ticker (FR-011)

- [ ] T023 Write a failing test in `tests/MarsTown.Desk.Tests/TickerTests.cs`: every desk action and every refusal gives one ticker line with source commander, Watney or the named agent, from templates, with no Claude session (004 US5). Run red, then add the templates in `src/MarsTown.Desk` registered with the 004 ticker registry; green.

## Phase 9: Panel (BLOCKED until the developer approves a desk mockup)

Do not start these tasks until the developer has approved the colony desk mockup (Picard note 4). All graphics are shapes drawn by code (004 FR-013) and state is never color alone (004 FR-016).

- [ ] T024 Write failing golden-image tests in `tests/MarsTown.App.Tests/Desk/DeskPanelGoldenTests.cs` (the 004 renderer): beacons with counts, an open list, the empty desk ("nothing is waiting"), the confirmation dialog naming what will be removed or changed (FR-009), deferred item mark. Run red (no panel, no approved image), then implement `src/MarsTown.App/Desk/` reading only `DeskView` and calling `DeskActions` (no private state, FR-010); the developer approves the first images and they are stored as golden.
- [ ] T025 Write a failing test that the panel calls `DeskActions` with `confirmed: false` first and `true` only after the dialog is accepted; run red; implement; green.

## Phase 10: Polish

- [ ] T026 Run the full desk and store fast suites and `pwsh tools/check.ps1`; update `quickstart.md` if a command differs; list any slow tests owed.
- [ ] T027 Run `node tools/check-md-links.mjs specs/006-colony-center-desk` and fix dead links.

## Dependencies

- Phase 2 needs 002 complete and 003's permission table. T003 to T007 before Phase 3 (question and merge beacons); T008 to T010 before Phase 3 and 4.
- US1 (Phase 3) and US3 (Phase 4) can be done in either order after Phase 2; US3 before US2, US4, US5 (guard first). US2, US4, US5 are independent of each other. Ticker after the actions. Panel after Phases 3 to 8 and the mockup.

## Parallel examples

- After Phase 2: T011 to T013 (US1) in parallel with T014 and T015 (US3), different files.
- After Phase 4: Phases 5, 6 and 7 can run in parallel (different test files; all add to `DeskActions.cs`, so merge their edits in order).

## Implementation strategy

MVP is US1, US3 and US2 (see, guard, Mark Planned), then US4 and US5, then ticker, then the panel after mockup approval.
